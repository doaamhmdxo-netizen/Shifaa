using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SHIFAA.Data;
using SHIFAA.Models;
using System.Diagnostics;
using System.Security;
using System.Text;

namespace SHIFAA.Controllers
{
    // الكنترولر ده بقى للصفحات العامة بس (الرئيسية، الشروط، الخصوصية، الرفض، الخطأ)
    // بيرث من BaseController عشان ياخد الـ _db جاهز منه
    public class HomeController : BaseController
    {
        // بنمرر الـ DbContext للـ BaseController عن طريق : base(db)
        // مشلناش DbHelper و IWebHostEnvironment لأن الكنترولر ده مبيستخدمهمش
        private readonly IAntiforgery _antiforgery;

        public HomeController(ShifaaDbContext db, IAntiforgery antiforgery) : base(db)
        {
            _antiforgery = antiforgery;
        }

        // بترجّع توكن الـ anti-forgery لسكريبتات الصفحة (الدعم والشات) من نفس الموقع بس
        [HttpGet]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult antiforgery_token()
        {
            var tokens = _antiforgery.GetAndStoreTokens(HttpContext);
            return Json(new { token = tokens.RequestToken });
        }

        // الصفحة الرئيسية
        public IActionResult Index()
        {
            return View();
        }

        // صفحة سياسة الخصوصية
        public IActionResult privacy_policy()
        {
            return View();
        }

        // صفحة الشروط والأحكام
        public IActionResult terms()
        {
            return View();
        }

        // صفحة الرفض (403): AuthorizeRole في BaseController بتوجه لها لو الـ role مش مطابق
        public IActionResult access_denied()
        {
            return View();
        }

        // أكشن إرسال رسالة الدعم: فضل هنا لأن الفورم بتاعه موجود في صفحات كتير مختلفة
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> send_support_message(SupportMessageInputModel input)
        {
            // اسم المرسل: من الفورم، وإلا من الـ Session، وإلا "زائر"
            var senderName = (input.SenderName ?? HttpContext.Session.GetString("UserName") ?? "زائر").Trim();
            var messageText = (input.Message ?? string.Empty).Trim();
            var isAjax = Request.Headers["X-Requested-With"] == "XMLHttpRequest";
            // بنقبل روابط من نفس الموقع بس، ولو الرابط غريب بنرجع للرئيسية بدل ما نرمي exception
            var returnUrl = !string.IsNullOrWhiteSpace(input.ReturnUrl) && Url.IsLocalUrl(input.ReturnUrl)
                ? input.ReturnUrl
                : "/Home/Index";

            // لو نص الرسالة فاضي منحفظش حاجة
            if (string.IsNullOrWhiteSpace(messageText))
            {
                if (isAjax) return BadRequest(new { ok = false, message = "نص الرسالة مطلوب." });
                TempData["SupportError"] = "يرجى كتابة نص رسالة الدعم قبل الإرسال.";
                return LocalRedirect(returnUrl);
            }

            // الدور والإيميل من الـ Session مش من الفورم، عشان محدش ينتحل صفة
            var sessionRole = HttpContext.Session.GetString("UserRole") ?? "visitor";
            string? email = null;
            var sessionUserId = HttpContext.Session.GetInt32("UserId");
            if (sessionUserId != null)
            {
                email = await _db.UserAccounts
                    .Where(u => u.Id == sessionUserId)
                    .Select(u => u.Email)
                    .FirstOrDefaultAsync();
            }

            static string Cut(string? v, int max) => string.IsNullOrWhiteSpace(v) ? string.Empty : (v.Trim().Length <= max ? v.Trim() : v.Trim()[..max]);

            var record = new SupportMessageRecord
            {
                SenderName = string.IsNullOrWhiteSpace(senderName) ? "مستخدم شفاء" : Cut(senderName, 150),
                Email = email,
                Role = sessionRole,
                Source = string.IsNullOrWhiteSpace(input.Source) ? "واجهة شفاء" : Cut(input.Source, 100),
                Kind = string.IsNullOrWhiteSpace(input.Kind) ? "استفسار" : Cut(input.Kind, 50),
                Subject = Cut(input.Subject, 120),
                Message = Cut(messageText, 3000),
                CreatedAt = DateTime.UtcNow
            };

            _db.SupportMessageRecords.Add(record);
            await _db.SaveChangesAsync();

            if (isAjax) return Ok(new { ok = true });

            TempData["SupportSuccess"] = "تم إرسال رسالتك إلى فريق الدعم بنجاح.";
            return LocalRedirect(returnUrl);
        }

        // صفحة الخطأ العامة
        // ResponseCache بيمنع المتصفح إنه يخزن صفحة الخطأ
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel
            {
                RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
            });
        }

        // عرض صفحة خطأ موحّدة لرموز HTTP (مثل 404 و 403 و 429)
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult HttpError(int code)
        {
            ViewBag.StatusCode = code;
            return View("~/Views/Shared/Error.cshtml", new ErrorViewModel
            {
                RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
            });
        }

        // خريطة الموقع الديناميكية لمحركات البحث (SEO Sitemap)
        [HttpGet("/sitemap.xml")]
        [ResponseCache(Duration = 3600)]
        public async Task<IActionResult> SitemapXml()
        {
            var baseUrl = $"{Request.Scheme}://{Request.Host}";
            var doctorIds = await _db.DoctorProfiles
                .AsNoTracking()
                .Include(d => d.UserAccount)
                .Where(d => d.UserAccount == null || d.UserAccount.AccountStatus == "نشط")
                .OrderBy(d => d.Id)
                .Select(d => d.Id)
                .ToListAsync();

            var sb = new StringBuilder();
            sb.AppendLine("<?xml version=\"1.0\" encoding=\"UTF-8\"?>");
            sb.AppendLine("<urlset xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\">");

            void AddUrl(string path, string priority, string freq)
            {
                var loc = SecurityElement.Escape($"{baseUrl}{path}");
                sb.AppendLine("  <url>");
                sb.AppendLine($"    <loc>{loc}</loc>");
                sb.AppendLine($"    <changefreq>{freq}</changefreq>");
                sb.AppendLine($"    <priority>{priority}</priority>");
                sb.AppendLine("  </url>");
            }

            AddUrl("/", "1.0", "daily");
            AddUrl("/Patient/find_doctor", "0.9", "daily");
            AddUrl("/Patient/nearest_pharmacy", "0.8", "weekly");
            AddUrl("/Home/privacy_policy", "0.4", "monthly");
            AddUrl("/Home/terms", "0.4", "monthly");

            foreach (var id in doctorIds)
            {
                AddUrl($"/Doctor/doctor_profile/{id}", "0.7", "weekly");
            }

            sb.AppendLine("</urlset>");
            return Content(sb.ToString(), "application/xml; charset=utf-8", Encoding.UTF8);
        }
    }
}