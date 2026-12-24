using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SHIFAA.Data;
using SHIFAA.Models;

namespace SHIFAA.Controllers
{
    // الكنترولر ده مسؤول عن صفحات المريض: الداشبورد وحجز موعد والبحث عن دكتور وأقرب صيدلية
    // بيرث من BaseController عشان ياخد _db و AuthorizeRole و GetDoctorItemsAsync منه
    public class PatientController : BaseController
    {
        private readonly IWebHostEnvironment _env;

        public PatientController(ShifaaDbContext db, IWebHostEnvironment env) : base(db)
        {
            _env = env;
        }

        // داشبورد المريض: بيعرض مواعيده وروشتاته
        public async Task<IActionResult> patient_dashboard()
        {
            // الحماية: لو مش مسجل دخول أو مش patient، بيتحول لصفحة الدخول أو الرفض
            var guard = AuthorizeRole("patient");
            if (guard != null) return guard;

            var userId = HttpContext.Session.GetInt32("UserId");
            var userName = HttpContext.Session.GetString("UserName") ?? string.Empty;

            // بنفلتر بالـ Id مش بالاسم، عشان مريضين بنفس الاسم ميشوفوش بيانات بعض
            // الشرط التاني (الاسم) للسجلات القديمة اللي معندهاش PatientUserId لسه، وممكن يتشال بعد تحديثها
            var appointments = await _db.AppointmentRecords
                .Where(a => a.PatientUserId == userId ||
                            (a.PatientUserId == null && a.PatientName == userName))
                .OrderByDescending(a => a.Id)
                .ToListAsync();

            var prescriptions = await _db.PrescriptionRecords
                .Where(p => p.PatientUserId == userId ||
                            (p.PatientUserId == null && p.PatientName == userName))
                .OrderByDescending(p => p.Id)
                .ToListAsync();

            var doctorUserIds = appointments
                .Where(a => a.DoctorUserId != null)
                .Select(a => a.DoctorUserId!.Value)
                .Distinct()
                .ToList();

            var doctorProfileIds = await _db.DoctorProfiles
                .AsNoTracking()
                .Where(d => doctorUserIds.Contains(d.UserAccountId))
                .ToDictionaryAsync(d => d.UserAccountId, d => d.Id);

            var model = new PatientDashboardViewModel
            {
                PatientDisplayName = string.IsNullOrWhiteSpace(userName) ? "مستخدم شفاء" : userName,
                Appointments = appointments,
                Prescriptions = prescriptions,
                DoctorProfileIds = doctorProfileIds,
                PatientAccount = userId.HasValue
                    ? await _db.UserAccounts.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId.Value)
                    : null,
                MedicalRecord = userId.HasValue
                    ? await _db.PatientMedicalRecords.AsNoTracking().FirstOrDefaultAsync(m => m.PatientUserId == userId.Value)
                    : null,
                ActiveWarnings = userId.HasValue
                    ? await GetUnreadWarningsAsync(userId.Value)
                    : new List<ModerationActionRecord>()
            };

            return View(model);
        }

        // تأكيد اطلاع المريض على إنذار إداري
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AcknowledgeWarning(int warningId)
        {
            var guard = AuthorizeRole("patient");
            if (guard != null) return guard;

            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId.HasValue)
            {
                await AcknowledgeWarningAsync(userId.Value, warningId);
            }
            return RedirectToAction(nameof(patient_dashboard));
        }

        // إلغاء موعد من طرف المريض
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelAppointment(int appointmentId)
        {
            var guard = AuthorizeRole("patient");
            if (guard != null) return guard;

            var userId = HttpContext.Session.GetInt32("UserId");
            var userName = HttpContext.Session.GetString("UserName") ?? string.Empty;

            var appt = await _db.AppointmentRecords.FirstOrDefaultAsync(a =>
                a.Id == appointmentId &&
                (a.PatientUserId == userId || (a.PatientUserId == null && a.PatientName == userName)));

            if (appt == null)
            {
                TempData["BookingError"] = "تعذر العثور على الموعد المطلوب.";
                return Redirect(Url.Action(nameof(patient_dashboard)) + "#my-appointments");
            }

            if (appt.Status == "مكتمل")
            {
                TempData["BookingError"] = "لا يمكن إلغاء موعد مكتمل.";
                return Redirect(Url.Action(nameof(patient_dashboard)) + "#my-appointments");
            }

            appt.Status = "ملغى";
            appt.AppointmentAt = null;
            await _db.SaveChangesAsync();

            TempData["BookingSuccess"] = "تم إلغاء الموعد بنجاح.";
            return Redirect(Url.Action(nameof(patient_dashboard)) + "#my-appointments");
        }

        // عرض صفحة حجز الموعد للدكتور اللي المريض اختاره
        // الرابط لازم يبعت رقم الدكتور (doctorId، أو id عشان لينكات الصفحات التانية)
        public async Task<IActionResult> book_appointment(int? doctorId = null, int? id = null)
        {
            var guard = AuthorizeRole("patient");
            if (guard != null) return guard;

            var doctors = await GetDoctorItemsAsync();
            var selectedId = doctorId ?? id;
            var doctor = doctors.FirstOrDefault(d => d.Id == selectedId);

            // لو مفيش دكتور مختار أو الرقم غلط، نرجعه يختار من صفحة البحث
            if (doctor == null)
            {
                return RedirectToAction(nameof(find_doctor));
            }

            var today = CairoNow().Date;
            int? doctorUserId = await _db.DoctorProfiles
                .Where(d => d.Id == doctor.Id)
                .Select(d => (int?)d.UserAccountId)
                .FirstOrDefaultAsync();

            var bookedSlots = doctorUserId == null
                ? new List<string>()
                : await _db.AppointmentRecords
                    .AsNoTracking()
                    .Where(a => a.DoctorUserId == doctorUserId && a.AppointmentAt != null && a.AppointmentAt >= today)
                    .Select(a => a.AppointmentAt!.Value.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture))
                    .ToListAsync();

            ViewBag.UserName = HttpContext.Session.GetString("UserName");
            ViewBag.Doctors = doctors;
            ViewBag.Doctor = doctor;
            ViewBag.Today = today;
            ViewBag.BookedSlots = bookedSlots;
            return View();
        }

        // استقبال بيانات الحجز وحفظها في الداتابيز
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> book_appointment(BookingInputModel input)
        {
            var guard = AuthorizeRole("patient");
            if (guard != null) return guard;

            // الدكتور بنجيبه من الداتابيز بالـ DoctorId، مش من اسم جاي من الفورم
            var doctors = await GetDoctorItemsAsync();
            var doctor = doctors.FirstOrDefault(d => d.Id == input.DoctorId);
            if (doctor == null)
            {
                TempData["BookingError"] = "يرجى اختيار الطبيب أولًا.";
                return RedirectToAction(nameof(find_doctor));
            }

            var doctorName = doctor.FullName;
            int? doctorUserId = await _db.DoctorProfiles
                .Where(d => d.Id == doctor.Id)
                .Select(d => (int?)d.UserAccountId)
                .FirstOrDefaultAsync();

            // بنحط الاسم والدكتور في ViewBag قبل أي return View()
            // عشان الصفحة تتعرض كاملة حتى لو في خطأ في الفورم
            var today = CairoNow().Date;
            var bookedSlots = doctorUserId == null
                ? new List<string>()
                : await _db.AppointmentRecords
                    .AsNoTracking()
                    .Where(a => a.DoctorUserId == doctorUserId && a.AppointmentAt != null && a.AppointmentAt >= today)
                    .Select(a => a.AppointmentAt!.Value.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture))
                    .ToListAsync();

            ViewBag.UserName = HttpContext.Session.GetString("UserName");
            ViewBag.Doctors = doctors;
            ViewBag.Doctor = doctor;
            ViewBag.Today = today;
            ViewBag.BookedSlots = bookedSlots;

            // الـ Id بيجي من الـ Session مش من الفورم، عشان محدش يحجز على حساب حد تاني
            var patientUserId = HttpContext.Session.GetInt32("UserId");

            var patientName = (input.PatientName ?? string.Empty).Trim();
            var phoneNumber = (input.PhoneNumber ?? string.Empty).Trim();
            var datePart = (input.AppointmentDate ?? string.Empty).Trim();
            var timePart = (input.AppointmentTime ?? string.Empty).Trim();
            var visitType = string.IsNullOrWhiteSpace(input.VisitType) ? "استشارة أونلاين (فيديو)" : input.VisitType.Trim();
            var notes = string.IsNullOrWhiteSpace(input.Notes) ? null : input.Notes.Trim();

            // الحقول المطلوبة: الاسم والموبايل واليوم والوقت
            if (string.IsNullOrWhiteSpace(patientName) ||
                string.IsNullOrWhiteSpace(phoneNumber) ||
                string.IsNullOrWhiteSpace(datePart) ||
                string.IsNullOrWhiteSpace(timePart))
            {
                TempData["BookingError"] = "يرجى اختيار اليوم والوقت وإدخال اسم المريض ورقم الموبايل.";
                return View();
            }

            // لازم التاريخ والوقت يتقرأوا بصيغة ثابتة (yyyy-MM-dd و HH:mm)، ولو الصيغة غلط نرفض الحجز
            if (!DateTime.TryParseExact($"{datePart} {timePart}", "yyyy-MM-dd HH:mm",
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out var appointmentAtValue))
            {
                TempData["BookingError"] = "صيغة اليوم أو الوقت غير صحيحة. يرجى اختيار الموعد من القائمة.";
                return View();
            }
            DateTime? appointmentAt = appointmentAtValue;

            // منع الحجز في الماضي (بتوقيت القاهرة)
            if (appointmentAtValue < CairoNow())
            {
                TempData["BookingError"] = "لا يمكن حجز موعد في وقت سابق. يرجى اختيار موعد قادم.";
                return View();
            }

            // منع حجز نفس الدكتور في نفس الميعاد مرتين
            if (doctorUserId != null)
            {
                var alreadyBooked = await _db.AppointmentRecords
                    .AnyAsync(a => a.DoctorUserId == doctorUserId && a.AppointmentAt == appointmentAt);

                if (alreadyBooked)
                {
                    TempData["BookingError"] = "هذا الموعد محجوز بالفعل مع الطبيب. يرجى اختيار وقت آخر.";
                    return View();
                }
            }

            // الموعد بيتخزن كنص (للعرض) وكـ DateTime (للفحص)، والحالة المبدئية "بانتظار التأكيد"
            var record = new AppointmentRecord
            {
                PatientUserId = patientUserId,
                DoctorUserId = doctorUserId,
                PatientName = patientName,
                PatientPhone = phoneNumber,
                DoctorName = doctorName,
                AppointmentTime = $"{datePart} {timePart}",
                AppointmentAt = appointmentAt,
                VisitType = visitType,
                Status = "بانتظار التأكيد",
                Notes = notes,
                CreatedAt = DateTime.UtcNow
            };

            _db.AppointmentRecords.Add(record);

            try
            {
                await _db.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                // أغلب الظن إن حد حجز نفس الميعاد في نفس اللحظة (القيد الفريد في الداتابيز)
                TempData["BookingError"] = "تعذر حفظ الحجز، ربما تم حجز هذا الموعد للتو. يرجى اختيار وقت آخر.";
                return View();
            }

            // Post/Redirect/Get: عشان تحديث الصفحة (F5) ميكررش الحجز
            TempData["BookingSuccess"] = "تم إرسال طلب الحجز للطبيب وبانتظار تأكيده.";
            return RedirectToAction(nameof(patient_dashboard));
        }

        // صفحة البحث عن دكتور: متاحة للزوار والمستخدمين المسجلين
        public async Task<IActionResult> find_doctor(
            string? searchTerm = null,
            string? specialty = null,
            string? area = null,
            decimal? maxPrice = null,
            string? sortBy = null)
        {
            // كل الأطباء الأول، عشان قايمة التخصصات والمناطق وأعلى سعر يتحسبوا من الكل مش من نتيجة البحث بس
            var all = await GetDoctorItemsAsync();

            var term = (searchTerm ?? string.Empty).Trim();
            var spec = (specialty ?? string.Empty).Trim();
            var areaVal = (area ?? string.Empty).Trim();

            IEnumerable<DoctorDirectoryViewModel> query = all;

            // البحث بالاسم أو التخصص أو العنوان
            if (term.Length > 0)
            {
                query = query.Where(d =>
                    (d.FullName ?? string.Empty).Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    (d.Specialty ?? string.Empty).Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    (d.ClinicAddress ?? string.Empty).Contains(term, StringComparison.OrdinalIgnoreCase));
            }

            // فلتر التخصص (يدعم الاسم الفعلي في قاعدة البيانات أو الاختصار الإنجليزي من لوحة المريض)
            if (spec.Length > 0)
            {
                var normalizedSpec = spec.ToLowerInvariant();
                query = normalizedSpec switch
                {
                    "cardiology" => query.Where(d =>
                        (d.Specialty ?? string.Empty).Contains("قلب", StringComparison.OrdinalIgnoreCase) ||
                        (d.Specialty ?? string.Empty).Contains("cardio", StringComparison.OrdinalIgnoreCase)),
                    "internal-medicine" => query.Where(d =>
                        (d.Specialty ?? string.Empty).Contains("باطن", StringComparison.OrdinalIgnoreCase) ||
                        (d.Specialty ?? string.Empty).Contains("internal", StringComparison.OrdinalIgnoreCase)),
                    "pediatrics" => query.Where(d =>
                        (d.Specialty ?? string.Empty).Contains("أطفال", StringComparison.OrdinalIgnoreCase) ||
                        (d.Specialty ?? string.Empty).Contains("اطفال", StringComparison.OrdinalIgnoreCase) ||
                        (d.Specialty ?? string.Empty).Contains("pediatric", StringComparison.OrdinalIgnoreCase)),
                    "dentistry" => query.Where(d =>
                        (d.Specialty ?? string.Empty).Contains("أسنان", StringComparison.OrdinalIgnoreCase) ||
                        (d.Specialty ?? string.Empty).Contains("اسنان", StringComparison.OrdinalIgnoreCase) ||
                        (d.Specialty ?? string.Empty).Contains("dent", StringComparison.OrdinalIgnoreCase)),
                    _ => query.Where(d => string.Equals(d.Specialty, spec, StringComparison.OrdinalIgnoreCase))
                };
            }

            // فلتر المنطقة / العنوان
            if (areaVal.Length > 0)
            {
                query = query.Where(d =>
                    (d.ClinicAddress ?? string.Empty).Contains(areaVal, StringComparison.OrdinalIgnoreCase) ||
                    (d.ClinicName ?? string.Empty).Contains(areaVal, StringComparison.OrdinalIgnoreCase));
            }

            // أعلى سعر كشف في النظام (بيتقرب لأقرب 50)، وده الحد الأقصى للشريط
            var maxFee = all.Count == 0 ? 800 : (int)(Math.Ceiling(all.Max(d => d.ConsultationFee) / 50m) * 50m);
            if (maxFee < 50) maxFee = 50;

            if (maxPrice.HasValue)
            {
                query = query.Where(d => d.ConsultationFee <= maxPrice.Value);
            }

            // الترتيب: الافتراضي الأحدث، ويدعم الترتيب بالسعر والخبرة والتقييم
            query = sortBy switch
            {
                "PriceLow" => query.OrderBy(d => d.ConsultationFee),
                "PriceHigh" => query.OrderByDescending(d => d.ConsultationFee),
                "Experience" => query.OrderByDescending(d => d.ExperienceYears),
                "Rating" => query.OrderByDescending(d => d.AverageRating).ThenByDescending(d => d.ReviewCount),
                _ => query
            };

            var defaultAreas = new[]
            {
                "القاهرة", "الجيزة", "الدقي", "المهندسين", "الزمالك", "مدينة نصر",
                "مصر الجديدة", "المعادي", "التجمع الخامس", "الشيخ زايد", "فيصل", "الهرم", "شبرا"
            };
            var addressAreas = all
                .Select(d => (d.ClinicAddress ?? string.Empty).Trim())
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Distinct();
            var areas = defaultAreas
                .Concat(addressAreas.Where(addr => !defaultAreas.Any(da => string.Equals(da, addr, StringComparison.OrdinalIgnoreCase))))
                .ToList();

            ViewBag.UserName = HttpContext.Session.GetString("UserName");
            ViewBag.Doctors = query.ToList();
            ViewBag.Specialties = all
                .Select(d => d.Specialty)
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Distinct()
                .OrderBy(x => x)
                .ToList();
            ViewBag.Areas = areas;
            ViewBag.SelectedArea = areaVal;
            ViewBag.MaxFee = maxFee;
            ViewBag.SelectedMax = maxPrice.HasValue ? (int)Math.Min(Math.Ceiling(maxPrice.Value), maxFee) : maxFee;
            ViewBag.SearchTerm = term;
            ViewBag.SelectedSpecialty = spec;
            ViewBag.SortBy = sortBy ?? string.Empty;

            return View();
        }

        // حفظ أو تحديث الملف الطبي للمريض في قاعدة البيانات
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveMedicalRecord(
            string? bloodType,
            decimal? heightCm,
            decimal? weightKg,
            int? bloodPressureSystolic,
            int? bloodPressureDiastolic,
            int? heartRateBpm,
            decimal? bodyTemperatureC,
            decimal? oxygenSaturationPercent,
            decimal? bloodGlucoseMgDl,
            string? measurementDate,
            string? allergies,
            string? chronicConditions,
            string? surgeries,
            string? medications,
            string? emergencyName,
            string? emergencyRelationship,
            string? emergencyPhone,
            string? notes)
        {
            var guard = AuthorizeRole("patient");
            if (guard != null) return guard;

            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null) return RedirectToAction("login", "Account");

            static string? Clean(string? v, int max = 2000)
            {
                if (string.IsNullOrWhiteSpace(v)) return null;
                var t = v.Trim();
                return t.Length <= max ? t : t[..max];
            }

            var record = await _db.PatientMedicalRecords
                .FirstOrDefaultAsync(m => m.PatientUserId == userId.Value);

            if (record == null)
            {
                record = new PatientMedicalRecord { PatientUserId = userId.Value };
                _db.PatientMedicalRecords.Add(record);
            }

            record.BloodType = Clean(bloodType, 16);
            record.HeightCm = heightCm.HasValue && heightCm.Value >= 30 && heightCm.Value <= 250 ? heightCm.Value : null;
            record.WeightKg = weightKg.HasValue && weightKg.Value >= 1 && weightKg.Value <= 500 ? weightKg.Value : null;
            record.BloodPressureSystolic = bloodPressureSystolic.HasValue && bloodPressureSystolic.Value >= 30 && bloodPressureSystolic.Value <= 300 ? bloodPressureSystolic.Value : null;
            record.BloodPressureDiastolic = bloodPressureDiastolic.HasValue && bloodPressureDiastolic.Value >= 20 && bloodPressureDiastolic.Value <= 200 ? bloodPressureDiastolic.Value : null;
            record.HeartRateBpm = heartRateBpm.HasValue && heartRateBpm.Value >= 1 && heartRateBpm.Value <= 300 ? heartRateBpm.Value : null;
            record.BodyTemperatureC = bodyTemperatureC.HasValue && bodyTemperatureC.Value >= 25 && bodyTemperatureC.Value <= 50 ? bodyTemperatureC.Value : null;
            record.OxygenSaturationPercent = oxygenSaturationPercent.HasValue && oxygenSaturationPercent.Value >= 1 && oxygenSaturationPercent.Value <= 100 ? oxygenSaturationPercent.Value : null;
            record.BloodGlucoseMgDl = bloodGlucoseMgDl.HasValue && bloodGlucoseMgDl.Value >= 1 && bloodGlucoseMgDl.Value <= 2000 ? bloodGlucoseMgDl.Value : null;
            record.MeasurementDate = Clean(measurementDate, 32);
            record.Allergies = Clean(allergies);
            record.ChronicConditions = Clean(chronicConditions);
            record.Surgeries = Clean(surgeries);
            record.Medications = Clean(medications);
            record.EmergencyName = Clean(emergencyName, 150);
            record.EmergencyRelationship = Clean(emergencyRelationship, 100);
            record.EmergencyPhone = Clean(emergencyPhone, 32);
            record.Notes = Clean(notes);
            record.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();
            TempData["MedicalSuccess"] = "تم حفظ ملفك الطبي في قاعدة البيانات بنجاح.";
            return Redirect(Url.Action(nameof(patient_dashboard)) + "#medical");
        }

        // تحديث بيانات وإعدادات حساب المريض في قاعدة البيانات
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateAccountSettings(
            string? fullName,
            string? email,
            string? phoneNumber,
            string? dateOfBirth,
            string? gender,
            string? city,
            bool emailNotifications = false,
            bool smsNotifications = false)
        {
            var guard = AuthorizeRole("patient");
            if (guard != null) return guard;

            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null) return RedirectToAction("login", "Account");

            var account = await _db.UserAccounts.FirstOrDefaultAsync(u => u.Id == userId.Value);
            if (account == null) return RedirectToAction("login", "Account");

            var cleanName = (fullName ?? string.Empty).Trim();
            var cleanEmail = (email ?? string.Empty).Trim().ToLowerInvariant();
            var cleanPhone = (phoneNumber ?? string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(cleanName) || string.IsNullOrWhiteSpace(cleanEmail) || string.IsNullOrWhiteSpace(cleanPhone))
            {
                TempData["SettingsError"] = "الاسم والبريد الإلكتروني ورقم الهاتف حقول مطلوبة.";
                return Redirect(Url.Action(nameof(patient_dashboard)) + "#settings");
            }

            if (cleanEmail.Length > 256 || cleanPhone.Length > 32 || cleanName.Length > 200)
            {
                TempData["SettingsError"] = "بعض البيانات المدخلة أطول من الحد المسموح.";
                return Redirect(Url.Action(nameof(patient_dashboard)) + "#settings");
            }

            if (await _db.UserAccounts.AnyAsync(u => u.Id != account.Id && u.Email.ToLower() == cleanEmail))
            {
                TempData["SettingsError"] = "هذا البريد الإلكتروني مستخدم في حساب آخر.";
                return Redirect(Url.Action(nameof(patient_dashboard)) + "#settings");
            }

            if (await _db.UserAccounts.AnyAsync(u => u.Id != account.Id && u.PhoneNumber == cleanPhone))
            {
                TempData["SettingsError"] = "رقم الهاتف مستخدم في حساب آخر.";
                return Redirect(Url.Action(nameof(patient_dashboard)) + "#settings");
            }

            account.FullName = cleanName;
            account.Email = cleanEmail;
            account.PhoneNumber = cleanPhone;
            account.DateOfBirth = string.IsNullOrWhiteSpace(dateOfBirth) ? null : dateOfBirth.Trim();
            account.Gender = string.IsNullOrWhiteSpace(gender) ? null : gender.Trim();
            account.City = string.IsNullOrWhiteSpace(city) ? null : city.Trim();
            account.EmailNotifications = emailNotifications;
            account.SmsNotifications = smsNotifications;

            await _db.SaveChangesAsync();
            HttpContext.Session.SetString("UserName", account.FullName);

            TempData["SettingsSuccess"] = "تم حفظ بيانات حسابك وإعداداتك في قاعدة البيانات بنجاح.";
            return Redirect(Url.Action(nameof(patient_dashboard)) + "#settings");
        }

        // صفحة أقرب صيدلية وعرض طلبات الروشتات المسجلة للمريض
        public async Task<IActionResult> nearest_pharmacy()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            var isLoggedInPatient = userId.HasValue && string.Equals(HttpContext.Session.GetString("UserRole"), "patient", StringComparison.OrdinalIgnoreCase);

            var model = new NearestPharmacyViewModel
            {
                UserName = HttpContext.Session.GetString("UserName"),
                IsLoggedInPatient = isLoggedInPatient
            };

            if (userId.HasValue)
            {
                var acc = await _db.UserAccounts.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId.Value);
                model.UserPhone = acc?.PhoneNumber ?? string.Empty;
                model.PharmacyOrders = await _db.PharmacyOrderRecords
                    .AsNoTracking()
                    .Where(o => o.PatientUserId == userId.Value)
                    .OrderByDescending(o => o.Id)
                    .ToListAsync();
            }

            return View(model);
        }

        // إرسال طلب روشتة فعلي إلى الصيدلية وحفظ الملف في الخادم وقاعدة البيانات
        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(6 * 1024 * 1024)]
        public async Task<IActionResult> SubmitPharmacyOrder(
            string? pharmacyName,
            IFormFile? prescriptionFile,
            string? deliveryAddress,
            string? deliveryPhone,
            string? notes)
        {
            var guard = AuthorizeRole("patient");
            if (guard != null) return guard;

            var userId = HttpContext.Session.GetInt32("UserId");
            var userName = HttpContext.Session.GetString("UserName") ?? "مريض شفاء";
            if (userId == null) return RedirectToAction("login", "Account");

            var pharmacy = (pharmacyName ?? string.Empty).Trim();
            var address = (deliveryAddress ?? string.Empty).Trim();
            var phone = (deliveryPhone ?? string.Empty).Trim();
            var cleanNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();

            if (string.IsNullOrWhiteSpace(pharmacy) || string.IsNullOrWhiteSpace(address) || string.IsNullOrWhiteSpace(phone))
            {
                TempData["PharmacyError"] = "يرجى اختيار الصيدلية وإدخال عنوان التوصيل ورقم التواصل.";
                return Redirect(Url.Action(nameof(nearest_pharmacy)) + "#prescription-order");
            }

            if (prescriptionFile == null || prescriptionFile.Length == 0)
            {
                TempData["PharmacyError"] = "يرجى إرفاق صورة أو ملف PDF للروشتة.";
                return Redirect(Url.Action(nameof(nearest_pharmacy)) + "#prescription-order");
            }

            if (prescriptionFile.Length > 5 * 1024 * 1024)
            {
                TempData["PharmacyError"] = "حجم ملف الروشتة يجب ألا يتجاوز 5 ميجابايت.";
                return Redirect(Url.Action(nameof(nearest_pharmacy)) + "#prescription-order");
            }

            var ext = Path.GetExtension(prescriptionFile.FileName ?? string.Empty).ToLowerInvariant();
            var allowedExts = new HashSet<string> { ".png", ".jpg", ".jpeg", ".webp", ".pdf" };
            if (!allowedExts.Contains(ext))
            {
                TempData["PharmacyError"] = "صيغة الملف غير مدعومة. يرجى رفع صورة (PNG/JPG/WEBP) أو PDF.";
                return Redirect(Url.Action(nameof(nearest_pharmacy)) + "#prescription-order");
            }

            var folder = Path.Combine(_env.ContentRootPath, "App_Data", "prescriptions");
            Directory.CreateDirectory(folder);
            var storedFileName = $"{Guid.NewGuid():N}{ext}";
            var fullPath = Path.Combine(folder, storedFileName);

            try
            {
                await using (var stream = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    await prescriptionFile.CopyToAsync(stream, HttpContext.RequestAborted);
                }

                var order = new PharmacyOrderRecord
                {
                    PatientUserId = userId.Value,
                    PatientName = userName,
                    PharmacyName = pharmacy.Length <= 200 ? pharmacy : pharmacy[..200],
                    PrescriptionFileName = Path.GetFileName(prescriptionFile.FileName),
                    StoredFileName = storedFileName,
                    FileContentType = prescriptionFile.ContentType,
                    DeliveryAddress = address.Length <= 500 ? address : address[..500],
                    DeliveryPhone = phone.Length <= 32 ? phone : phone[..32],
                    Notes = cleanNotes != null && cleanNotes.Length > 1000 ? cleanNotes[..1000] : cleanNotes,
                    Status = "بانتظار مراجعة الصيدلية",
                    CreatedAt = DateTime.UtcNow
                };

                _db.PharmacyOrderRecords.Add(order);
                await _db.SaveChangesAsync();

                TempData["PharmacySuccess"] = $"تم إرسال طلب الروشتة رقم #{order.Id} إلى ({order.PharmacyName}) وحفظه بنجاح.";
                return Redirect(Url.Action(nameof(nearest_pharmacy)) + "#orders-history");
            }
            catch
            {
                if (System.IO.File.Exists(fullPath)) System.IO.File.Delete(fullPath);
                throw;
            }
        }

        // عرض/تحميل ملف الروشتة المرفوع لصاحب الطلب أو الأدمن فقط
        [HttpGet]
        public async Task<IActionResult> DownloadPrescriptionFile(int id)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            var role = (HttpContext.Session.GetString("UserRole") ?? string.Empty).Trim().ToLowerInvariant();
            if (userId == null) return RedirectToAction("login", "Account");

            var order = await _db.PharmacyOrderRecords.AsNoTracking().FirstOrDefaultAsync(o => o.Id == id);
            if (order == null || string.IsNullOrWhiteSpace(order.StoredFileName)) return NotFound();

            if (role != "admin" && order.PatientUserId != userId.Value)
            {
                return RedirectToAction("access_denied", "Home");
            }

            var fullPath = Path.Combine(_env.ContentRootPath, "App_Data", "prescriptions", order.StoredFileName);
            if (!System.IO.File.Exists(fullPath)) return NotFound();

            var contentType = string.IsNullOrWhiteSpace(order.FileContentType) ? "application/octet-stream" : order.FileContentType;
            return PhysicalFile(fullPath, contentType, order.PrescriptionFileName ?? order.StoredFileName);
        }

        // الوقت الحالي بتوقيت القاهرة (الاسم بيختلف بين Linux و Windows)
        private static DateTime CairoNow()
        {
            try
            {
                return TimeZoneInfo.ConvertTime(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo"));
            }
            catch (TimeZoneNotFoundException)
            {
                return TimeZoneInfo.ConvertTime(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("Egypt Standard Time"));
            }
        }
    }
}
