using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SHIFAA.Data;
using SHIFAA.Models;

namespace SHIFAA.Controllers
{
    // الكنترولر ده مسؤول عن صفحات الدكتور: الداشبورد وإدارة المواعيد وإصدار الروشتة والبروفايل
    public class DoctorController : BaseController
    {
        public DoctorController(ShifaaDbContext db) : base(db)
        {
        }

        // داشبورد الدكتور: بيعرض مواعيده وروشتاته ومرضاه وملفه المهني
        public async Task<IActionResult> doctor_dashboard()
        {
            var guard = AuthorizeRole("doctor");
            if (guard != null) return guard;

            var doctorId = HttpContext.Session.GetInt32("UserId");
            var doctorName = HttpContext.Session.GetString("UserName") ?? string.Empty;

            var appointments = await _db.AppointmentRecords
                .AsNoTracking()
                .Where(a => a.DoctorUserId == doctorId ||
                            (a.DoctorUserId == null && a.DoctorName == doctorName))
                .OrderByDescending(a => a.Id)
                .ToListAsync();

            var prescriptions = await _db.PrescriptionRecords
                .AsNoTracking()
                .Where(p => p.DoctorUserId == doctorId ||
                            (p.DoctorUserId == null && p.DoctorName == doctorName))
                .OrderByDescending(p => p.Id)
                .ToListAsync();

            var doctorProfile = await _db.DoctorProfiles
                .AsNoTracking()
                .FirstOrDefaultAsync(d => d.UserAccountId == doctorId);

            var reviews = await _db.DoctorReviewRecords
                .AsNoTracking()
                .Where(r => r.DoctorUserId == doctorId)
                .OrderByDescending(r => r.UpdatedAt)
                .ToListAsync();

            var patientIds = appointments
                .Where(a => a.PatientUserId != null)
                .Select(a => a.PatientUserId!.Value)
                .Distinct()
                .ToList();

            var patientMedicalRecords = patientIds.Count == 0
                ? new Dictionary<int, PatientMedicalRecord>()
                : await _db.PatientMedicalRecords
                    .AsNoTracking()
                    .Where(m => patientIds.Contains(m.PatientUserId))
                    .ToDictionaryAsync(m => m.PatientUserId);

            var model = new DoctorDashboardViewModel
            {
                DoctorDisplayName = string.IsNullOrWhiteSpace(doctorName) ? "د. محمد حسن" : doctorName,
                DoctorUserId = doctorId,
                DoctorProfile = doctorProfile,
                Appointments = appointments,
                Prescriptions = prescriptions,
                Reviews = reviews,
                ReviewCount = reviews.Count,
                AverageRating = reviews.Count == 0 ? 0.0 : Math.Round(reviews.Average(r => r.Rating), 1),
                PatientMedicalRecords = patientMedicalRecords,
                ActiveWarnings = doctorId.HasValue
                    ? await GetUnreadWarningsAsync(doctorId.Value)
                    : new List<ModerationActionRecord>()
            };

            return View(model);
        }

        // تأكيد اطلاع الطبيب على إنذار إداري
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AcknowledgeWarning(int warningId)
        {
            var guard = AuthorizeRole("doctor");
            if (guard != null) return guard;

            var doctorId = HttpContext.Session.GetInt32("UserId");
            if (doctorId.HasValue)
            {
                await AcknowledgeWarningAsync(doctorId.Value, warningId);
            }
            return RedirectToAction(nameof(doctor_dashboard));
        }

        // تحديث حالة الموعد (تأكيد / إتمام / إلغاء) من لوحة الطبيب
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateAppointmentStatus(int appointmentId, string status)
        {
            var guard = AuthorizeRole("doctor");
            if (guard != null) return guard;

            var doctorId = HttpContext.Session.GetInt32("UserId");
            var doctorName = HttpContext.Session.GetString("UserName") ?? string.Empty;
            var normalizedStatus = (status ?? string.Empty).Trim();

            if (normalizedStatus is not ("تم التأكيد" or "مكتمل" or "ملغى"))
            {
                TempData["DashboardError"] = "حالة الموعد المطلوبة غير صالحة.";
                return RedirectToAction(nameof(doctor_dashboard));
            }

            var appt = await _db.AppointmentRecords.FirstOrDefaultAsync(a =>
                a.Id == appointmentId &&
                (a.DoctorUserId == doctorId || (a.DoctorUserId == null && a.DoctorName == doctorName)));

            if (appt == null)
            {
                TempData["DashboardError"] = "لم يتم العثور على الموعد المطلوب أو لا تملك صلاحية تعديله.";
                return RedirectToAction(nameof(doctor_dashboard));
            }

            appt.Status = normalizedStatus;
            if (normalizedStatus == "ملغى")
            {
                appt.AppointmentAt = null;
            }
            if (appt.DoctorUserId == null && doctorId != null)
            {
                appt.DoctorUserId = doctorId;
            }

            await _db.SaveChangesAsync();
            TempData["DashboardSuccess"] = $"تم تحديث حالة موعد المريض ({appt.PatientName}) إلى: {normalizedStatus}.";
            return Redirect(Url.Action(nameof(doctor_dashboard)) + "#appointments");
        }

        // استقبال فورم إصدار الروشتة وحفظها
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> create_prescription(PrescriptionInputModel input)
        {
            var guard = AuthorizeRole("doctor");
            if (guard != null) return guard;

            var doctorId = HttpContext.Session.GetInt32("UserId");
            var doctorName = HttpContext.Session.GetString("UserName") ?? string.Empty;
            var details = (input.Details ?? string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(details))
            {
                TempData["PrescriptionError"] = "يرجى إدخال تفاصيل الروشتة.";
                return Redirect(Url.Action(nameof(doctor_dashboard)) + "#prescriptions");
            }

            int? patientUserId = input.PatientUserId;
            var patientName = (input.PatientName ?? string.Empty).Trim();

            if (patientUserId.HasValue && patientUserId.Value > 0)
            {
                var linkedAppt = await _db.AppointmentRecords
                    .AsNoTracking()
                    .Where(a => a.DoctorUserId == doctorId && a.PatientUserId == patientUserId.Value)
                    .OrderByDescending(a => a.Id)
                    .FirstOrDefaultAsync();

                if (linkedAppt == null)
                {
                    TempData["PrescriptionError"] = "هذا المريض ليس لديه حجز مسجل معك.";
                    return Redirect(Url.Action(nameof(doctor_dashboard)) + "#prescriptions");
                }

                if (string.IsNullOrWhiteSpace(patientName))
                {
                    patientName = linkedAppt.PatientName;
                }
            }
            else
            {
                if (string.IsNullOrWhiteSpace(patientName))
                {
                    TempData["PrescriptionError"] = "يرجى اختيار المريض وإدخال تفاصيل الروشتة.";
                    return Redirect(Url.Action(nameof(doctor_dashboard)) + "#prescriptions");
                }

                patientUserId = await _db.AppointmentRecords
                    .Where(a => a.DoctorUserId == doctorId &&
                                a.PatientName == patientName &&
                                a.PatientUserId != null)
                    .OrderByDescending(a => a.Id)
                    .Select(a => a.PatientUserId)
                    .FirstOrDefaultAsync();

                if (patientUserId == null)
                {
                    TempData["PrescriptionError"] = "لا يوجد حجز مسجل بهذا الاسم معك. اختر المريض من القائمة.";
                    return Redirect(Url.Action(nameof(doctor_dashboard)) + "#prescriptions");
                }
            }

            var record = new PrescriptionRecord
            {
                PatientUserId = patientUserId,
                DoctorUserId = doctorId,
                PatientName = patientName,
                DoctorName = doctorName,
                Details = details,
                Status = "تم إصدارها",
                CreatedAt = DateTime.UtcNow
            };

            _db.PrescriptionRecords.Add(record);
            await _db.SaveChangesAsync();

            TempData["PrescriptionSuccess"] = $"تم إصدار الروشتة للمريض ({patientName}) وحفظها في قاعدة البيانات.";
            return Redirect(Url.Action(nameof(doctor_dashboard)) + "#prescriptions");
        }

        // تحديث بيانات الملف المهني للطبيب في قاعدة البيانات
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateProfile(DoctorProfileInputModel input)
        {
            var guard = AuthorizeRole("doctor");
            if (guard != null) return guard;

            var doctorId = HttpContext.Session.GetInt32("UserId");
            var profile = await _db.DoctorProfiles.FirstOrDefaultAsync(d => d.UserAccountId == doctorId);

            if (profile == null)
            {
                TempData["DashboardError"] = "تعذر العثور على الملف المهني للطبيب.";
                return Redirect(Url.Action(nameof(doctor_dashboard)) + "#settings");
            }

            if (string.IsNullOrWhiteSpace(input.Specialty) ||
                string.IsNullOrWhiteSpace(input.ClinicName) ||
                string.IsNullOrWhiteSpace(input.ClinicAddress) ||
                input.ConsultationFee < 0 ||
                input.ExperienceYears < 0)
            {
                TempData["DashboardError"] = "يرجى التأكد من صحة التخصص وبيانات العيادة وسعر الكشف وسنوات الخبرة.";
                return Redirect(Url.Action(nameof(doctor_dashboard)) + "#settings");
            }

            profile.Specialty = input.Specialty.Trim();
            profile.ExperienceYears = Math.Clamp(input.ExperienceYears, 0, 70);
            profile.ConsultationFee = input.ConsultationFee;
            profile.HospitalName = string.IsNullOrWhiteSpace(input.HospitalName) ? null : input.HospitalName.Trim();
            profile.ClinicName = input.ClinicName.Trim();
            profile.ClinicAddress = input.ClinicAddress.Trim();
            profile.Bio = string.IsNullOrWhiteSpace(input.Bio) ? null : input.Bio.Trim();

            await _db.SaveChangesAsync();
            TempData["DashboardSuccess"] = "تم تحديث بيانات ملفك المهني في قاعدة البيانات.";
            return Redirect(Url.Action(nameof(doctor_dashboard)) + "#settings");
        }

        // صفحة بروفايل الدكتور: بتتعرض للمريض من نتايج البحث
        public async Task<IActionResult> doctor_profile(int id)
        {
            var guard = AuthorizeRole("patient");
            if (guard != null) return guard;

            var profile = await _db.DoctorProfiles
                .Include(d => d.UserAccount)
                .FirstOrDefaultAsync(d => d.Id == id);

            if (profile == null || (profile.UserAccount != null && CheckAccountModeration(profile.UserAccount) != null))
            {
                return RedirectToAction("find_doctor", "Patient");
            }

            var patientId = HttpContext.Session.GetInt32("UserId");
            var reviews = await _db.DoctorReviewRecords
                .AsNoTracking()
                .Where(r => r.DoctorProfileId == profile.Id)
                .OrderByDescending(r => r.UpdatedAt)
                .ToListAsync();

            var canReview = patientId.HasValue && await _db.AppointmentRecords
                .AsNoTracking()
                .AnyAsync(a => a.PatientUserId == patientId.Value &&
                               a.DoctorUserId == profile.UserAccountId &&
                               a.Status != "ملغى");

            var myReview = patientId.HasValue
                ? reviews.FirstOrDefault(r => r.PatientUserId == patientId.Value)
                : null;

            var model = new DoctorPublicProfileViewModel
            {
                UserName = HttpContext.Session.GetString("UserName"),
                Profile = profile,
                Reviews = reviews,
                ReviewCount = reviews.Count,
                AverageRating = reviews.Count == 0 ? 0.0 : Math.Round(reviews.Average(r => r.Rating), 1),
                CanReview = canReview,
                MyReview = myReview
            };
            return View(model);
        }

        // إرسال أو تعديل تقييم المريض للطبيب
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitReview(int doctorProfileId, int rating, string? comment)
        {
            var guard = AuthorizeRole("patient");
            if (guard != null) return guard;

            var patientId = HttpContext.Session.GetInt32("UserId");
            var patientName = HttpContext.Session.GetString("UserName") ?? "مريض";

            if (patientId == null)
            {
                return RedirectToAction("login", "Account");
            }

            var profile = await _db.DoctorProfiles
                .AsNoTracking()
                .Include(d => d.UserAccount)
                .FirstOrDefaultAsync(d => d.Id == doctorProfileId);

            if (profile == null || (profile.UserAccount != null && CheckAccountModeration(profile.UserAccount) != null))
            {
                TempData["BookingError"] = "تعذر العثور على الطبيب المطلوب.";
                return RedirectToAction("find_doctor", "Patient");
            }

            if (rating < 1 || rating > 5)
            {
                TempData["ReviewError"] = "يرجى اختيار تقييم من ١ إلى ٥ نجوم.";
                return Redirect(Url.Action(nameof(doctor_profile), new { id = doctorProfileId }) + "#reviews");
            }

            var hasAppointment = await _db.AppointmentRecords
                .AsNoTracking()
                .AnyAsync(a => a.PatientUserId == patientId.Value &&
                               a.DoctorUserId == profile.UserAccountId &&
                               a.Status != "ملغى");

            if (!hasAppointment)
            {
                TempData["ReviewError"] = "يمكنك تقييم الطبيب فقط بعد حجز موعد معه.";
                return Redirect(Url.Action(nameof(doctor_profile), new { id = doctorProfileId }) + "#reviews");
            }

            var cleanComment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();
            if (cleanComment != null && cleanComment.Length > 1000)
            {
                cleanComment = cleanComment[..1000];
            }

            var existing = await _db.DoctorReviewRecords
                .FirstOrDefaultAsync(r => r.DoctorUserId == profile.UserAccountId && r.PatientUserId == patientId.Value);

            if (existing != null)
            {
                existing.Rating = rating;
                existing.Comment = cleanComment;
                existing.PatientName = patientName;
                existing.DoctorName = profile.UserAccount?.FullName ?? existing.DoctorName;
                existing.UpdatedAt = DateTime.UtcNow;
                TempData["ReviewSuccess"] = "تم تحديث تقييمك للطبيب بنجاح.";
            }
            else
            {
                _db.DoctorReviewRecords.Add(new DoctorReviewRecord
                {
                    DoctorProfileId = profile.Id,
                    DoctorUserId = profile.UserAccountId,
                    PatientUserId = patientId.Value,
                    PatientName = patientName,
                    DoctorName = profile.UserAccount?.FullName ?? "طبيب",
                    Rating = rating,
                    Comment = cleanComment,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                });
                TempData["ReviewSuccess"] = "شكرًا لك! تم إضافة تقييمك للطبيب بنجاح.";
            }

            await _db.SaveChangesAsync();
            return Redirect(Url.Action(nameof(doctor_profile), new { id = doctorProfileId }) + "#reviews");
        }
    }
}
