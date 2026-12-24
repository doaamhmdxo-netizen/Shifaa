using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SHIFAA.Data;
using SHIFAA.Models;
using System.Security.Cryptography;
using System.Text;

namespace SHIFAA.Controllers
{
    // الكلاس الأساسي الذي ترث منه باقي الكنترولرز للحصول على الوظائف المشتركة
    public abstract class BaseController : Controller
    {
        protected readonly ShifaaDbContext _db;
        private static readonly PasswordHasher<UserAccount> PasswordHasher = new();

        protected BaseController(ShifaaDbContext db)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
        }

        // فحص حالة الحساب (حظر / إيقاف مؤقت) وتحديث الإيقاف المنتهي تلقائيًا
        protected string? CheckAccountModeration(UserAccount account)
        {
            if (account == null) return "تعذر التحقق من الحساب.";

            if (string.Equals(account.AccountStatus, "محظور", StringComparison.Ordinal))
            {
                return string.IsNullOrWhiteSpace(account.ModerationReason)
                    ? "تم حظر هذا الحساب من قِبل الإدارة."
                    : $"تم حظر هذا الحساب من قِبل الإدارة. السبب: {account.ModerationReason}";
            }

            if (string.Equals(account.AccountStatus, "موقوف مؤقتًا", StringComparison.Ordinal))
            {
                if (account.SuspendedUntilUtc.HasValue && account.SuspendedUntilUtc.Value <= DateTime.UtcNow)
                {
                    account.AccountStatus = "نشط";
                    account.SuspendedUntilUtc = null;
                    account.ModerationReason = null;
                    return null;
                }

                var untilText = account.SuspendedUntilUtc.HasValue
                    ? $" حتى {account.SuspendedUntilUtc.Value.AddHours(2):yyyy-MM-dd HH:mm}"
                    : string.Empty;
                var reasonText = string.IsNullOrWhiteSpace(account.ModerationReason)
                    ? string.Empty
                    : $" السبب: {account.ModerationReason}";

                return $"هذا الحساب موقوف مؤقتًا من قِبل الإدارة{untilText}.{reasonText}";
            }

            return null;
        }

        // التحقق من تسجيل الدخول وصلاحية المستخدم وحالة حسابه قبل تنفيذ الأكشن
        protected IActionResult? AuthorizeRole(string requiredRole)
        {
            if (string.IsNullOrWhiteSpace(requiredRole))
            {
                throw new ArgumentException(
                    "يجب تحديد نوع الصلاحية المطلوبة.",
                    nameof(requiredRole)
                );
            }

            var userId = HttpContext.Session.GetInt32("UserId");
            var userRole = HttpContext.Session.GetString("UserRole");

            if (userId == null || userId <= 0 || string.IsNullOrWhiteSpace(userRole))
            {
                return RedirectToAction("login", "Account");
            }

            var account = _db.UserAccounts.FirstOrDefault(u => u.Id == userId.Value);
            if (account == null)
            {
                HttpContext.Session.Clear();
                return RedirectToAction("login", "Account");
            }

            var statusBefore = account.AccountStatus;
            var moderationMsg = CheckAccountModeration(account);
            if (statusBefore != account.AccountStatus)
            {
                _db.SaveChanges();
            }

            if (!string.IsNullOrEmpty(moderationMsg))
            {
                HttpContext.Session.Clear();
                TempData["LoginError"] = moderationMsg;
                return RedirectToAction("login", "Account");
            }

            if (!string.Equals(
                userRole.Trim(),
                requiredRole.Trim(),
                StringComparison.OrdinalIgnoreCase))
            {
                return RedirectToAction("access_denied", "Home");
            }

            return null;
        }

        protected async Task<List<ModerationActionRecord>> GetUnreadWarningsAsync(int userId)
        {
            return await _db.ModerationActionRecords
                .AsNoTracking()
                .Where(m => m.TargetUserId == userId && m.ActionType == "تحذير" && !m.IsAcknowledged)
                .OrderByDescending(m => m.Id)
                .ToListAsync();
        }

        protected async Task AcknowledgeWarningAsync(int userId, int warningId)
        {
            var record = await _db.ModerationActionRecords
                .FirstOrDefaultAsync(m => m.Id == warningId && m.TargetUserId == userId && m.ActionType == "تحذير");
            if (record != null && !record.IsAcknowledged)
            {
                record.IsAcknowledged = true;
                await _db.SaveChangesAsync();
            }
        }

        protected static string HashPassword(string password)
        {
            if (string.IsNullOrWhiteSpace(password))
            {
                throw new ArgumentException(
                    "كلمة المرور لا يمكن أن تكون فارغة.",
                    nameof(password)
                );
            }

            return PasswordHasher.HashPassword(new UserAccount(), password);
        }

        protected static bool VerifyPassword(UserAccount account, string password)
        {
            if (account == null || string.IsNullOrEmpty(account.PasswordHash) ||
                string.IsNullOrEmpty(password))
            {
                return false;
            }

            var storedHash = account.PasswordHash;

            if (storedHash.Length == 64 &&
                storedHash.All(Uri.IsHexDigit))
            {
                byte[] oldHash;

                try
                {
                    oldHash = Convert.FromHexString(storedHash);
                }
                catch (FormatException)
                {
                    return false;
                }

                var enteredHash = SHA256.HashData(
                    Encoding.UTF8.GetBytes(password)
                );

                if (!CryptographicOperations.FixedTimeEquals(
                    oldHash,
                    enteredHash))
                {
                    return false;
                }

                account.PasswordHash = HashPassword(password);

                return true;
            }

            var result = PasswordHasher.VerifyHashedPassword(
                account,
                storedHash,
                password
            );

            if (result == PasswordVerificationResult.Failed)
            {
                return false;
            }

            if (result == PasswordVerificationResult.SuccessRehashNeeded)
            {
                account.PasswordHash = HashPassword(password);
            }

            return true;
        }

        protected static string BuildConversationKey(int? userA, int? userB)
        {
            if (userA == null || userB == null ||
                userA <= 0 || userB <= 0)
            {
                return string.Empty;
            }

            var firstId = Math.Min(userA.Value, userB.Value);
            var secondId = Math.Max(userA.Value, userB.Value);

            return $"{firstId}_{secondId}";
        }

        // جلب قائمة الأطباء النشطين فقط (مع متوسط التقييم وعدد التقييمات)
        protected async Task<List<DoctorDirectoryViewModel>> GetDoctorItemsAsync()
        {
            var now = DateTime.UtcNow;
            var items = await (
                from doc in _db.DoctorProfiles.AsNoTracking()
                join acc in _db.UserAccounts.AsNoTracking()
                    on doc.UserAccountId equals acc.Id
                where acc.AccountStatus != "محظور" &&
                      (acc.AccountStatus != "موقوف مؤقتًا" || (acc.SuspendedUntilUtc != null && acc.SuspendedUntilUtc <= now))
                orderby doc.Id descending
                select new DoctorDirectoryViewModel
                {
                    Id = doc.Id,
                    UserAccountId = doc.UserAccountId,
                    FullName = acc.FullName,
                    Specialty = doc.Specialty,
                    ClinicName = doc.ClinicName,
                    ClinicAddress = doc.ClinicAddress,
                    ConsultationFee = doc.ConsultationFee,
                    ExperienceYears = doc.ExperienceYears
                }
            ).ToListAsync();

            var reviewStats = await _db.DoctorReviewRecords
                .AsNoTracking()
                .GroupBy(r => r.DoctorProfileId)
                .Select(g => new
                {
                    DoctorProfileId = g.Key,
                    Avg = g.Average(x => x.Rating),
                    Count = g.Count()
                })
                .ToListAsync();

            foreach (var item in items)
            {
                var stat = reviewStats.FirstOrDefault(s => s.DoctorProfileId == item.Id);
                if (stat != null)
                {
                    item.AverageRating = Math.Round(stat.Avg, 1);
                    item.ReviewCount = stat.Count;
                }
            }

            return items;
        }
    }
}
