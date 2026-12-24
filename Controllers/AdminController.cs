using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SHIFAA.Data;
using SHIFAA.Models;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace SHIFAA.Controllers
{
    // الكنترولر ده مسؤول عن صفحات الأدمن: لوحة النظرة العامة، إدارة السجلات، الرقابة والمخالفات، رسائل الدعم، والدعوات
    public class AdminController : BaseController
    {
        public AdminController(ShifaaDbContext db) : base(db)
        {
        }

        // لوحة الأدمن: بتعرض إحصائيات عامة وبيانات حقيقية من قاعدة البيانات
        public async Task<IActionResult> admin_overview()
        {
            var guard = AuthorizeRole("admin");
            if (guard != null) return guard;

            var adminDisplayName = HttpContext.Session.GetString("UserName") ?? "مسؤول النظام";
            var currentAdminId = HttpContext.Session.GetInt32("UserId");

            // تحديث الإيقافات المؤقتة المنتهية تلقائيًا
            var nowUtc = DateTime.UtcNow;
            var expiredSuspensions = await _db.UserAccounts
                .Where(u => u.AccountStatus == "موقوف مؤقتًا" && u.SuspendedUntilUtc != null && u.SuspendedUntilUtc <= nowUtc)
                .ToListAsync();
            if (expiredSuspensions.Count > 0)
            {
                foreach (var acc in expiredSuspensions)
                {
                    acc.AccountStatus = "نشط";
                    acc.SuspendedUntilUtc = null;
                    acc.ModerationReason = null;
                }
                await _db.SaveChangesAsync();
            }

            var totalUsers = await _db.UserAccounts.CountAsync();
            var totalAppointments = await _db.AppointmentRecords.CountAsync();
            var totalPrescriptions = await _db.PrescriptionRecords.CountAsync();

            var supportMessages = await _db.SupportMessageRecords
                .AsNoTracking()
                .OrderByDescending(m => m.Id)
                .ToListAsync();

            var doctors = await _db.DoctorProfiles
                .AsNoTracking()
                .Include(d => d.UserAccount)
                .OrderByDescending(d => d.Id)
                .ToListAsync();

            var patients = await _db.UserAccounts
                .AsNoTracking()
                .Where(u => u.Role == "patient")
                .OrderByDescending(u => u.Id)
                .ToListAsync();

            var appointments = await _db.AppointmentRecords
                .AsNoTracking()
                .OrderByDescending(a => a.Id)
                .ToListAsync();

            var moderationLogs = await _db.ModerationActionRecords
                .AsNoTracking()
                .OrderByDescending(m => m.Id)
                .Take(100)
                .ToListAsync();

            var reviews = await _db.DoctorReviewRecords
                .AsNoTracking()
                .OrderByDescending(r => r.UpdatedAt)
                .ToListAsync();

            var prescriptions = await _db.PrescriptionRecords
                .AsNoTracking()
                .OrderByDescending(p => p.Id)
                .ToListAsync();

            var pharmacyOrders = await _db.PharmacyOrderRecords
                .AsNoTracking()
                .OrderByDescending(o => o.Id)
                .ToListAsync();

            // حساب إحصائيات الحالات الفعلية للمواعيد
            var totalAppts = appointments.Count;
            var completedCount = appointments.Count(a => a.Status == "مكتمل");
            var cancelledCount = appointments.Count(a => a.Status == "ملغى");
            var upcomingCount = totalAppts - completedCount - cancelledCount;

            var completedPct = totalAppts == 0 ? 0 : (int)Math.Round(completedCount * 100.0 / totalAppts);
            var upcomingPct = totalAppts == 0 ? 0 : (int)Math.Round(upcomingCount * 100.0 / totalAppts);
            var cancelledPct = totalAppts == 0 ? 0 : Math.Max(0, 100 - completedPct - upcomingPct);

            // بيانات الرسم البياني لآخر 6 شهور من قاعدة البيانات
            var months = Enumerable.Range(0, 6)
                .Select(offset => new DateTime(nowUtc.Year, nowUtc.Month, 1).AddMonths(offset - 5))
                .ToList();

            var arCulture = CultureInfo.GetCultureInfo("ar-EG");
            var enCulture = CultureInfo.GetCultureInfo("en-US");
            var chartLabelsAr = months.Select(m => m.ToString("MMMM", arCulture)).ToList();
            var chartLabelsEn = months.Select(m => m.ToString("MMM", enCulture)).ToList();
            var chartCounts = months.Select(m =>
                appointments.Count(a =>
                {
                    var d = a.AppointmentAt ?? a.CreatedAt;
                    return d.Year == m.Year && d.Month == m.Month;
                })).ToList();

            var model = new AdminOverviewViewModel
            {
                AdminDisplayName = adminDisplayName,
                CurrentAdminId = currentAdminId,
                TotalUsers = totalUsers,
                TotalAppointments = totalAppointments,
                TotalPrescriptions = totalPrescriptions,
                SupportMessages = supportMessages,
                Doctors = doctors,
                Patients = patients,
                Appointments = appointments,
                ModerationLogs = moderationLogs,
                Reviews = reviews,
                Prescriptions = prescriptions,
                PharmacyOrders = pharmacyOrders,
                CompletedPct = completedPct,
                UpcomingPct = upcomingPct,
                CancelledPct = cancelledPct,
                ChartLabelsAr = chartLabelsAr,
                ChartLabelsEn = chartLabelsEn,
                ChartCounts = chartCounts
            };

            return View(model);
        }

        // حذف تقييم غير لائق بواسطة الأدمن
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteReview(int reviewId)
        {
            var guard = AuthorizeRole("admin");
            if (guard != null) return guard;

            var review = await _db.DoctorReviewRecords.FirstOrDefaultAsync(r => r.Id == reviewId);
            if (review == null)
            {
                TempData["AdminError"] = "لم يتم العثور على التقييم المطلوب.";
                return Redirect(Url.Action(nameof(admin_overview)) + "#reviews");
            }

            _db.DoctorReviewRecords.Remove(review);
            await _db.SaveChangesAsync();

            TempData["AdminSuccess"] = $"تم حذف تقييم المريض ({review.PatientName}) للطبيب ({review.DoctorName}).";
            return Redirect(Url.Action(nameof(admin_overview)) + "#reviews");
        }

        // تنفيذ إجراء رقابي من الأدمن على مريض أو طبيب (تحذير / إيقاف مؤقت / حظر / تفعيل)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ModerateUser(AdminModerationInputModel input)
        {
            var guard = AuthorizeRole("admin");
            if (guard != null) return guard;

            var safeTab = input.ReturnTab is "doctors" or "patients" or "moderation" ? input.ReturnTab : "doctors";
            var redirectUrl = Url.Action(nameof(admin_overview)) + $"#{safeTab}";

            var adminId = HttpContext.Session.GetInt32("UserId");
            var adminName = HttpContext.Session.GetString("UserName") ?? "مسؤول النظام";

            var normalizedAction = (input.ActionType ?? string.Empty).Trim();
            var cleanReason = (input.Reason ?? string.Empty).Trim();

            if (normalizedAction is not ("تحذير" or "إيقاف مؤقت" or "حظر" or "تفعيل الحساب"))
            {
                TempData["AdminError"] = "نوع الإجراء الرقابي غير صالح.";
                return Redirect(redirectUrl);
            }

            if (string.IsNullOrWhiteSpace(cleanReason))
            {
                TempData["AdminError"] = "يجب كتابة سبب الإجراء الرقابي بوضوح.";
                return Redirect(redirectUrl);
            }

            if (cleanReason.Length > 500)
            {
                cleanReason = cleanReason[..500];
            }

            if (adminId.HasValue && input.TargetUserId == adminId.Value)
            {
                TempData["AdminError"] = "لا يمكنك تنفيذ إجراء حظر أو إيقاف على حسابك الشخصي.";
                return Redirect(redirectUrl);
            }

            var target = await _db.UserAccounts.FirstOrDefaultAsync(u => u.Id == input.TargetUserId);
            if (target == null)
            {
                TempData["AdminError"] = "لم يتم العثور على حساب المستخدم المحدد.";
                return Redirect(redirectUrl);
            }

            if (string.Equals(target.Role, "admin", StringComparison.OrdinalIgnoreCase))
            {
                TempData["AdminError"] = "لا يمكن حظر أو إيقاف حسابات الإدارة من هذه الشاشة.";
                return Redirect(redirectUrl);
            }

            int? appliedDays = null;
            DateTime? expiresAt = null;

            switch (normalizedAction)
            {
                case "تحذير":
                    target.WarningCount += 1;
                    target.ModerationReason = cleanReason;
                    break;

                case "إيقاف مؤقت":
                    appliedDays = Math.Clamp(input.DurationDays, 1, 365);
                    expiresAt = DateTime.UtcNow.AddDays(appliedDays.Value);
                    target.AccountStatus = "موقوف مؤقتًا";
                    target.SuspendedUntilUtc = expiresAt;
                    target.ModerationReason = cleanReason;
                    break;

                case "حظر":
                    target.AccountStatus = "محظور";
                    target.SuspendedUntilUtc = null;
                    target.ModerationReason = cleanReason;
                    break;

                case "تفعيل الحساب":
                    target.AccountStatus = "نشط";
                    target.SuspendedUntilUtc = null;
                    target.ModerationReason = null;
                    break;
            }

            var log = new ModerationActionRecord
            {
                TargetUserId = target.Id,
                TargetName = target.FullName,
                TargetRole = target.Role,
                AdminUserId = adminId,
                AdminName = adminName,
                ActionType = normalizedAction,
                Reason = cleanReason,
                DurationDays = appliedDays,
                ExpiresAtUtc = expiresAt,
                IsAcknowledged = normalizedAction != "تحذير",
                CreatedAt = DateTime.UtcNow
            };

            _db.ModerationActionRecords.Add(log);
            await _db.SaveChangesAsync();

            TempData["AdminSuccess"] = $"تم تنفيذ إجراء ({normalizedAction}) على حساب ({target.FullName}) بنجاح.";
            return Redirect(redirectUrl);
        }

        // إلغاء أي موعد على المنصة بواسطة الأدمن
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AdminCancelAppointment(int appointmentId)
        {
            var guard = AuthorizeRole("admin");
            if (guard != null) return guard;

            var appt = await _db.AppointmentRecords.FirstOrDefaultAsync(a => a.Id == appointmentId);
            if (appt == null)
            {
                TempData["AdminError"] = "لم يتم العثور على الموعد المطلوب.";
                return Redirect(Url.Action(nameof(admin_overview)) + "#appointments");
            }

            if (appt.Status == "مكتمل")
            {
                TempData["AdminError"] = "لا يمكن إلغاء موعد مكتمل بالفعل.";
                return Redirect(Url.Action(nameof(admin_overview)) + "#appointments");
            }

            appt.Status = "ملغى";
            appt.AppointmentAt = null;
            await _db.SaveChangesAsync();

            TempData["AdminSuccess"] = $"تم إلغاء الموعد رقم #{appt.Id} وإتاحة التوقيت مجددًا.";
            return Redirect(Url.Action(nameof(admin_overview)) + "#appointments");
        }

        // تحديث حالة رسالة دعم وإضافة رد الأدمن
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateSupportMessage(int messageId, string status, string? reply)
        {
            var guard = AuthorizeRole("admin");
            if (guard != null) return guard;

            var normalizedStatus = (status ?? string.Empty).Trim();
            if (normalizedStatus is not ("جديدة" or "قيد المراجعة" or "تم الرد" or "مغلقة"))
            {
                TempData["AdminError"] = "حالة رسالة الدعم غير صالحة.";
                return Redirect(Url.Action(nameof(admin_overview)) + "#messages");
            }

            var msg = await _db.SupportMessageRecords.FirstOrDefaultAsync(m => m.Id == messageId);
            if (msg == null)
            {
                TempData["AdminError"] = "لم يتم العثور على رسالة الدعم.";
                return Redirect(Url.Action(nameof(admin_overview)) + "#messages");
            }

            msg.Status = normalizedStatus;
            if (!string.IsNullOrWhiteSpace(reply))
            {
                msg.Reply = reply.Trim();
                if (normalizedStatus == "جديدة")
                {
                    msg.Status = "تم الرد";
                }
            }

            await _db.SaveChangesAsync();
            TempData["AdminSuccess"] = $"تم تحديث رسالة الدعم رقم #{msg.Id}.";
            return Redirect(Url.Action(nameof(admin_overview)) + "#messages");
        }

        // تصدير تقارير CSV حقيقية من قاعدة البيانات
        [HttpGet]
        public async Task<IActionResult> ExportReport(string kind = "appointments")
        {
            var guard = AuthorizeRole("admin");
            if (guard != null) return guard;

            static string Csv(string? v) => "\"" + (v ?? string.Empty).Replace("\"", "\"\"") + "\"";
            var sb = new StringBuilder();

            if (string.Equals(kind, "support", StringComparison.OrdinalIgnoreCase))
            {
                var msgs = await _db.SupportMessageRecords.AsNoTracking().OrderByDescending(m => m.Id).ToListAsync();
                sb.AppendLine("Id,SenderName,Email,Role,Kind,Subject,Message,Status,Reply,CreatedAt");
                foreach (var m in msgs)
                {
                    sb.AppendLine(string.Join(",",
                        m.Id,
                        Csv(m.SenderName),
                        Csv(m.Email),
                        Csv(m.Role),
                        Csv(m.Kind),
                        Csv(m.Subject),
                        Csv(m.Message),
                        Csv(m.Status),
                        Csv(m.Reply),
                        Csv(m.CreatedAt.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture))));
                }
                var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
                return File(bytes, "text/csv; charset=utf-8", "shifaa-support-messages.csv");
            }
            else
            {
                var appts = await _db.AppointmentRecords.AsNoTracking().OrderByDescending(a => a.Id).ToListAsync();
                sb.AppendLine("Id,PatientName,PatientPhone,DoctorName,AppointmentTime,VisitType,Status,Notes,CreatedAt");
                foreach (var a in appts)
                {
                    sb.AppendLine(string.Join(",",
                        a.Id,
                        Csv(a.PatientName),
                        Csv(a.PatientPhone),
                        Csv(a.DoctorName),
                        Csv(a.AppointmentTime),
                        Csv(a.VisitType),
                        Csv(a.Status),
                        Csv(a.Notes),
                        Csv(a.CreatedAt.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture))));
                }
                var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
                return File(bytes, "text/csv; charset=utf-8", "shifaa-appointments-report.csv");
            }
        }

        // تحديث حالة طلب الصيدلية بواسطة الأدمن
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdatePharmacyOrderStatus(int orderId, string status)
        {
            var guard = AuthorizeRole("admin");
            if (guard != null) return guard;

            string[] allowed = { "بانتظار مراجعة الصيدلية", "قيد التجهيز", "تم التأكيد", "تم التوصيل", "ملغى" };
            if (!allowed.Contains(status))
            {
                TempData["AdminError"] = "حالة طلب الصيدلية غير صالحة.";
                return Redirect(Url.Action(nameof(admin_overview)) + "#integrations");
            }

            var order = await _db.PharmacyOrderRecords.FirstOrDefaultAsync(o => o.Id == orderId);
            if (order == null)
            {
                TempData["AdminError"] = "لم يتم العثور على طلب الصيدلية المطلوب.";
                return Redirect(Url.Action(nameof(admin_overview)) + "#integrations");
            }

            order.Status = status;
            await _db.SaveChangesAsync();

            TempData["AdminSuccess"] = $"تم تحديث حالة طلب الصيدلية (#{order.Id}) إلى: {status}.";
            return Redirect(Url.Action(nameof(admin_overview)) + "#integrations");
        }

        // إنشاء رابط دعوة لأدمن جديد
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateAdminInvite(string? invitedEmail = null, int expiresInHours = 48)
        {
            var guard = AuthorizeRole("admin");
            if (guard != null) return guard;

            var rawToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant();

            var invite = new AdminInvite
            {
                Token = rawToken,
                InvitedEmail = string.IsNullOrWhiteSpace(invitedEmail) ? null : invitedEmail.Trim().ToLowerInvariant(),
                ExpiresAt = DateTime.UtcNow.AddHours(Math.Clamp(expiresInHours, 1, 168)),
                IsUsed = false,
                CreatedAt = DateTime.UtcNow
            };

            _db.AdminInvites.Add(invite);
            await _db.SaveChangesAsync();

            var inviteUrl = Url.Action("register", "Account", new { inviteToken = rawToken }, Request.Scheme);
            TempData["AdminInviteUrl"] = inviteUrl;

            return Redirect(Url.Action(nameof(admin_overview)) + "#admin-invites");
        }
    }
}
