
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using SHIFAA.Data;
using SHIFAA.Models;
using System.Globalization;
using System.Net.Mail;

namespace SHIFAA.Controllers
{
    // الكنترولر المسؤول عن تسجيل الدخول وإنشاء الحساب وإدارة الجلسات
    public class AccountController : BaseController
    {
        public AccountController(ShifaaDbContext db) : base(db)
        {
        }

        // التحقق مما إذا كان الطلب قادمًا من JavaScript
        private bool IsAjaxRequest()
        {
            return Request.Headers["X-Requested-With"] == "XMLHttpRequest" ||
                   Request.ContentType?.Contains(
                       "application/json",
                       StringComparison.OrdinalIgnoreCase
                   ) == true;
        }

        // تجهيز البيانات المطلوبة لصفحة التسجيل
        private async Task PrepareRegisterViewAsync(string? inviteToken)
        {
            ViewBag.InviteToken = inviteToken;
            ViewBag.IsValidInvite = false;

            if (string.IsNullOrWhiteSpace(inviteToken))
                return;

            var token = inviteToken.Trim();

            var invite = await _db.AdminInvites
                .AsNoTracking()
                .FirstOrDefaultAsync(i => i.Token == token);

            if (invite != null &&
                !invite.IsUsed &&
                invite.ExpiresAt > DateTime.UtcNow)
            {
                ViewBag.IsValidInvite = true;
                ViewBag.InvitedEmail = invite.InvitedEmail;
            }
        }

        // عرض صفحة تسجيل الدخول
        [HttpGet]
        public IActionResult login()
        {
            return View();
        }

        // استقبال بيانات تسجيل الدخول والتحقق منها
        [HttpPost]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("auth")]
        public async Task<IActionResult> login(LoginInputModel input)
        {
            // تحديد البريد أو رقم الهاتف حتى لو كان أحد الحقلين فارغًا
            var emailValue = input.Email?.Trim();
            var identifierValue = input.Identifier?.Trim();

            var identifier = !string.IsNullOrWhiteSpace(emailValue)
                ? emailValue
                : identifierValue ?? string.Empty;

            var password = input.Password ?? string.Empty;

            if (string.IsNullOrWhiteSpace(identifier) ||
                string.IsNullOrWhiteSpace(password))
            {
                const string message =
                    "يرجى إدخال البريد الإلكتروني أو رقم الهاتف وكلمة المرور.";

                if (IsAjaxRequest())
                {
                    return BadRequest(new { ok = false, message });
                }

                TempData["LoginError"] = message;
                return View(input);
            }

            // البحث عن الحساب باستخدام البريد الإلكتروني أو رقم الهاتف
            var normalizedIdentifier = identifier.ToLowerInvariant();

            var account = await _db.UserAccounts.FirstOrDefaultAsync(u =>
                u.Email.ToLower() == normalizedIdentifier ||
                u.PhoneNumber == identifier
            );

            // التحقق من كلمة المرور بالطريقة الجديدة أو القديمة
            if (account == null || !VerifyPassword(account, password))
            {
                if (IsAjaxRequest())
                {
                    return Unauthorized(new
                    {
                        ok = false,
                        message = "بيانات الدخول غير صحيحة."
                    });
                }

                TempData["LoginError"] = "بيانات الدخول غير صحيحة.";
                return View(input);
            }

            // حفظ تحديث التشفير إذا كانت كلمة المرور قديمة
            await _db.SaveChangesAsync();

            // التحقق من الحظر أو الإيقاف المؤقت قبل إنشاء الجلسة
            var moderationMsg = CheckAccountModeration(account);
            await _db.SaveChangesAsync();

            if (!string.IsNullOrEmpty(moderationMsg))
            {
                if (IsAjaxRequest())
                {
                    return Unauthorized(new { ok = false, message = moderationMsg });
                }

                TempData["LoginError"] = moderationMsg;
                return View(input);
            }

            // التأكد من أن نوع الحساب من الأنواع المسموح بها
            var role = string.IsNullOrWhiteSpace(account.Role)
                ? "patient"
                : account.Role.Trim().ToLowerInvariant();

            if (role is not ("patient" or "doctor" or "admin"))
            {
                if (IsAjaxRequest())
                {
                    return Unauthorized(new
                    {
                        ok = false,
                        message = "نوع الحساب غير صالح."
                    });
                }

                TempData["LoginError"] = "تعذر التحقق من صلاحيات الحساب.";
                return View(input);
            }

            // مسح الجلسة السابقة لتقليل مخاطر إعادة استخدام بيانات الجلسة
            HttpContext.Session.Clear();

            // تخزين بيانات الحساب في الجلسة بعد نجاح تسجيل الدخول
            HttpContext.Session.SetInt32("UserId", account.Id);
            HttpContext.Session.SetString("UserRole", role);
            HttpContext.Session.SetString("UserName", account.FullName);

            // تحديد لوحة التحكم المناسبة حسب نوع الحساب
            var redirectUrl = role switch
            {
                "doctor" =>
                    Url.Action("doctor_dashboard", "Doctor")
                    ?? "/Doctor/doctor_dashboard",

                "admin" =>
                    Url.Action("admin_overview", "Admin")
                    ?? "/Admin/admin_overview",

                _ =>
                    Url.Action("patient_dashboard", "Patient")
                    ?? "/Patient/patient_dashboard"
            };

            // إرجاع بيانات المستخدم إلى JavaScript عند استخدام طلب AJAX
            if (IsAjaxRequest())
            {
                return Ok(new
                {
                    ok = true,
                    redirectUrl,
                    user = new
                    {
                        id = account.Id,
                        name = account.FullName,
                        email = account.Email,
                        phone = account.PhoneNumber,
                        role
                    }
                });
            }

            return Redirect(redirectUrl);
        }

        // تسجيل الخروج ومسح بيانات الجلسة
        [HttpGet]
        public IActionResult logout()
        {
            HttpContext.Session.Clear();

            return RedirectToAction(nameof(login));
        }

        // عرض صفحة إنشاء الحساب والتحقق من رابط دعوة الأدمن
        [HttpGet]
        public async Task<IActionResult> register(string? inviteToken = null)
        {
            await PrepareRegisterViewAsync(inviteToken);

            return View();
        }

        // استقبال بيانات التسجيل وإنشاء الحساب
        [HttpPost]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("auth")]
        public async Task<IActionResult> register(RegisterInputModel input)
        {
            var fullName = (input.FullName ?? string.Empty).Trim();
            var email = (input.Email ?? string.Empty).Trim().ToLowerInvariant();
            var phoneNumber = (input.PhoneNumber ?? string.Empty).Trim();
            var password = input.Password ?? string.Empty;

            var role = (input.AccountRole ?? "patient")
                .Trim()
                .ToLowerInvariant();

            // التحقق من وجود دعوة أدمن صالحة
            AdminInvite? validInvite = null;

            if (!string.IsNullOrWhiteSpace(input.InviteToken))
            {
                var token = input.InviteToken.Trim();

                validInvite = await _db.AdminInvites
                    .FirstOrDefaultAsync(i => i.Token == token);

                if (validInvite == null ||
                    validInvite.IsUsed ||
                    validInvite.ExpiresAt <= DateTime.UtcNow)
                {
                    TempData["RegisterError"] =
                        "رابط دعوة الأدمن غير صالح أو منتهي الصلاحية أو مستخدم من قبل.";

                    await PrepareRegisterViewAsync(input.InviteToken);
                    return View(input);
                }

                // التأكد من تطابق البريد مع البريد المحدد في الدعوة
                if (!string.IsNullOrWhiteSpace(validInvite.InvitedEmail) &&
                    !string.Equals(
                        validInvite.InvitedEmail.Trim(),
                        email,
                        StringComparison.OrdinalIgnoreCase))
                {
                    TempData["RegisterError"] =
                        "هذا الرابط مخصص لبريد إلكتروني محدد.";

                    await PrepareRegisterViewAsync(input.InviteToken);
                    return View(input);
                }

                role = "admin";
            }
            else if (role is not ("patient" or "doctor"))
            {
                // منع إنشاء حساب أدمن دون دعوة صالحة
                role = "patient";
            }

            // التحقق من الموافقة على الشروط والأحكام
            if (!input.AcceptTerms)
            {
                TempData["RegisterError"] =
                    "يجب الموافقة على الشروط والأحكام وسياسة الخصوصية لإتمام التسجيل.";

                await PrepareRegisterViewAsync(input.InviteToken);
                return View(input);
            }

            // التحقق من البيانات الأساسية
            if (string.IsNullOrWhiteSpace(fullName) ||
                string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(phoneNumber) ||
                password.Length < 12)
            {
                TempData["RegisterError"] =
                    "يرجى إدخال جميع البيانات الأساسية بشكل صحيح، وكلمة مرور لا تقل عن 12 حرفًا.";

                await PrepareRegisterViewAsync(input.InviteToken);
                return View(input);
            }

            // التحقق من صحة تنسيق البريد الإلكتروني
            try
            {
                var mailAddress = new MailAddress(email);

                if (!string.Equals(
                    mailAddress.Address,
                    email,
                    StringComparison.OrdinalIgnoreCase))
                {
                    throw new FormatException();
                }
            }
            catch (FormatException)
            {
                TempData["RegisterError"] =
                    "يرجى إدخال بريد إلكتروني صحيح.";

                await PrepareRegisterViewAsync(input.InviteToken);
                return View(input);
            }

            // التحقق من أطوال البيانات لتتناسب مع أعمدة قاعدة البيانات
            if (email.Length > 256 || phoneNumber.Length > 32 ||
                fullName.Length > 200)
            {
                TempData["RegisterError"] =
                    "بعض البيانات المدخلة أطول من الحد المسموح.";

                await PrepareRegisterViewAsync(input.InviteToken);
                return View(input);
            }

            // التأكد من عدم تسجيل البريد الإلكتروني من قبل
            var emailExists = await _db.UserAccounts
                .AnyAsync(u => u.Email == email);

            if (emailExists)
            {
                TempData["RegisterError"] =
                    "هذا البريد الإلكتروني مسجل بالفعل في شفاء.";

                await PrepareRegisterViewAsync(input.InviteToken);
                return View(input);
            }

            // التأكد من عدم تسجيل رقم الهاتف من قبل
            var phoneExists = await _db.UserAccounts
                .AnyAsync(u => u.PhoneNumber == phoneNumber);

            if (phoneExists)
            {
                TempData["RegisterError"] =
                    "رقم الهاتف مسجل بالفعل في شفاء.";

                await PrepareRegisterViewAsync(input.InviteToken);
                return View(input);
            }

            // تجهيز بيانات الطبيب إذا كان نوع الحساب طبيبًا
            int experienceYears = 0;
            decimal consultationFee = 0;

            if (role == "doctor")
            {
                var experienceText = input.ExperienceYears ?? "0";
                var feeText = input.ConsultationFee ?? "0";

                // قراءة سنوات الخبرة
                if (!int.TryParse(
                    experienceText,
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out experienceYears) ||
                    experienceYears < 0)
                {
                    TempData["RegisterError"] =
                        "يرجى إدخال عدد سنوات خبرة صحيح.";

                    await PrepareRegisterViewAsync(input.InviteToken);
                    return View(input);
                }

                // قراءة رسوم الاستشارة
                var feeParsed = decimal.TryParse(
                    feeText,
                    NumberStyles.Number,
                    CultureInfo.InvariantCulture,
                    out consultationFee
                );

                if (!feeParsed)
                {
                    feeParsed = decimal.TryParse(
                        feeText,
                        NumberStyles.Number,
                        CultureInfo.CurrentCulture,
                        out consultationFee
                    );
                }

                if (!feeParsed || consultationFee < 0)
                {
                    TempData["RegisterError"] =
                        "يرجى إدخال رسوم استشارة صحيحة.";

                    await PrepareRegisterViewAsync(input.InviteToken);
                    return View(input);
                }

                if (string.IsNullOrWhiteSpace(input.Specialty) ||
                    string.IsNullOrWhiteSpace(input.LicenseNumber))
                {
                    TempData["RegisterError"] =
                        "يرجى إدخال التخصص ورقم ترخيص الطبيب.";

                    await PrepareRegisterViewAsync(input.InviteToken);
                    return View(input);
                }
            }

            // تجهيز الحساب الجديد باستخدام تشفير كلمات المرور الآمن
            var account = new UserAccount
            {
                FullName = fullName,
                Email = email,
                PhoneNumber = phoneNumber,
                PasswordHash = HashPassword(password),
                Role = role,
                CreatedAt = DateTime.UtcNow
            };

            // تنفيذ إنشاء الحساب والبروفايل واستخدام الدعوة داخل معاملة واحدة
            await using var transaction =
                await _db.Database.BeginTransactionAsync();

            try
            {
                _db.UserAccounts.Add(account);
                await _db.SaveChangesAsync();

                // إنشاء ملف الطبيب المرتبط بالحساب إذا كان المستخدم طبيبًا
                if (role == "doctor")
                {
                    var doctorProfile = new DoctorProfile
                    {
                        UserAccountId = account.Id,
                        Specialty = (input.Specialty ?? "طب عام").Trim(),
                        LicenseNumber = (input.LicenseNumber ?? string.Empty).Trim(),
                        ExperienceYears = experienceYears,
                        ConsultationFee = consultationFee,
                        HospitalName = string.IsNullOrWhiteSpace(input.HospitalName)
                            ? null
                            : input.HospitalName.Trim(),
                        ClinicName = string.IsNullOrWhiteSpace(input.ClinicName)
                            ? "عيادة شفاء"
                            : input.ClinicName.Trim(),
                        ClinicAddress = (input.ClinicAddress ?? string.Empty).Trim(),
                        Bio = string.IsNullOrWhiteSpace(input.Bio)
                            ? null
                            : input.Bio.Trim()
                    };

                    _db.DoctorProfiles.Add(doctorProfile);
                }

                // تعليم دعوة الأدمن بأنها استُخدمت لمنع إعادة استخدامها
                if (validInvite != null)
                {
                    validInvite.IsUsed = true;
                }

                await _db.SaveChangesAsync();

                // اعتماد كل عمليات الحفظ معًا
                await transaction.CommitAsync();
            }
            catch (DbUpdateException)
            {
                await transaction.RollbackAsync();

                TempData["RegisterError"] =
                    "تعذر إنشاء الحساب. قد يكون البريد الإلكتروني أو رقم الهاتف مسجلًا بالفعل.";

                await PrepareRegisterViewAsync(input.InviteToken);
                return View(input);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }

            // تسجيل دخول المستخدم بعد اكتمال إنشاء الحساب بنجاح
            HttpContext.Session.Clear();

            HttpContext.Session.SetInt32("UserId", account.Id);
            HttpContext.Session.SetString("UserRole", role);
            HttpContext.Session.SetString("UserName", account.FullName);

            // توجيه المستخدم إلى لوحة التحكم المناسبة
            return role switch
            {
                "doctor" =>
                    RedirectToAction("doctor_dashboard", "Doctor"),

                "admin" =>
                    RedirectToAction("admin_overview", "Admin"),

                _ =>
                    RedirectToAction("patient_dashboard", "Patient")
            };
        }

        // فحص فوري أثناء خطوات التسجيل: التأكد إن البريد أو رقم الموبايل أو دعوة الأدمن مش مستخدمة أو غير صالحة
        [HttpGet]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public async Task<IActionResult> CheckAvailability(string? field, string? value)
        {
            var normalizedField = (field ?? string.Empty).Trim().ToLowerInvariant();
            var rawValue = (value ?? string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(rawValue))
            {
                return Json(new { available = true });
            }

            switch (normalizedField)
            {
                case "email":
                {
                    var email = rawValue.ToLowerInvariant();
                    var exists = await _db.UserAccounts.AsNoTracking().AnyAsync(u => u.Email.ToLower() == email);
                    return Json(exists
                        ? new { available = false, message = "هذا البريد الإلكتروني مسجل بالفعل في شفاء." }
                        : new { available = true, message = string.Empty });
                }
                case "phone":
                {
                    var exists = await _db.UserAccounts.AsNoTracking().AnyAsync(u => u.PhoneNumber == rawValue);
                    return Json(exists
                        ? new { available = false, message = "رقم الهاتف مسجل بالفعل في شفاء." }
                        : new { available = true, message = string.Empty });
                }
                case "invite":
                {
                    var token = rawValue;
                    if (Uri.TryCreate(rawValue, UriKind.Absolute, out var uri))
                    {
                        var query = Microsoft.AspNetCore.WebUtilities.QueryHelpers.ParseQuery(uri.Query);
                        if (query.TryGetValue("inviteToken", out var extracted) && !string.IsNullOrWhiteSpace(extracted))
                        {
                            token = extracted.ToString().Trim();
                        }
                    }

                    var invite = await _db.AdminInvites.AsNoTracking().FirstOrDefaultAsync(i => i.Token == token);
                    if (invite == null || invite.IsUsed || invite.ExpiresAt <= DateTime.UtcNow)
                    {
                        return Json(new { available = false, message = "رابط أو رمز الدعوة غير صالح أو منتهي الصلاحية أو مستخدم من قبل." });
                    }

                    return Json(new { available = true, message = string.Empty, invitedEmail = invite.InvitedEmail });
                }
                default:
                    return Json(new { available = true, message = string.Empty });
            }
        }

        // عرض صفحة استرجاع كلمة المرور
        [HttpGet]
        public IActionResult forgot_password()
        {
            return View();
        }

        // عرض صفحة إرسال رابط الاسترجاع
        [HttpGet]
        public IActionResult reset_link_sent()
        {
            return View();
        }

        // عرض صفحة إعادة تعيين كلمة المرور
        [HttpGet]
        public IActionResult reset_password()
        {
            return View();
        }

        // عرض صفحة تأكيد تحديث كلمة المرور
        [HttpGet]
        public IActionResult password_updated()
        {
            return View();
        }

        // عرض صفحة التحقق من البريد الإلكتروني
        [HttpGet]
        public IActionResult verify_email()
        {
            return View();
        }

        // عرض صفحة التحقق بخطوتين
        [HttpGet]
        public IActionResult two_factor()
        {
            return View();
        }
    }
}
