
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SHIFAA.Data;
using SHIFAA.Models;

namespace SHIFAA.Controllers
{
    // مسؤول عن جلب رسائل المحادثات وإرسال الرسائل النصية والصوتية
    public class ChatController : BaseController
    {
        private readonly IWebHostEnvironment _env;

        public ChatController(ShifaaDbContext db, IWebHostEnvironment env)
            : base(db)
        {
            _env = env;
        }

        // التأكد من أن المستخدمين حسابان موجودان وبينهما حجز مسجل
        private async Task<bool> CanUsersChatAsync(int senderId, int receiverId)
        {
            if (senderId <= 0 || receiverId <= 0 || senderId == receiverId)
                return false;

            var users = await _db.UserAccounts
                .AsNoTracking()
                .Where(u => u.Id == senderId || u.Id == receiverId)
                .Select(u => new { u.Id, u.Role, u.AccountStatus, u.SuspendedUntilUtc })
                .ToListAsync();

            if (users.Count != 2)
                return false;

            var now = DateTime.UtcNow;
            if (users.Any(u => u.AccountStatus == "محظور" ||
                               (u.AccountStatus == "موقوف مؤقتًا" && (u.SuspendedUntilUtc == null || u.SuspendedUntilUtc > now))))
                return false;

            var sender = users.FirstOrDefault(u => u.Id == senderId);
            var receiver = users.FirstOrDefault(u => u.Id == receiverId);

            if (sender == null || receiver == null)
                return false;

            // المحادثة تكون بين مريض وطبيب فقط
            var validRoles =
                (sender.Role.Equals("patient", StringComparison.OrdinalIgnoreCase) &&
                 receiver.Role.Equals("doctor", StringComparison.OrdinalIgnoreCase))
                ||
                (sender.Role.Equals("doctor", StringComparison.OrdinalIgnoreCase) &&
                 receiver.Role.Equals("patient", StringComparison.OrdinalIgnoreCase));

            if (!validRoles)
                return false;

            // لازم يكون فيه حجز يربط المريض بالطبيب
            return await _db.AppointmentRecords.AnyAsync(a =>
                (a.PatientUserId == senderId && a.DoctorUserId == receiverId) ||
                (a.PatientUserId == receiverId && a.DoctorUserId == senderId));
        }

        // جلب قائمة المحادثات المتاحة للمستخدم الحالي من قاعدة البيانات (بناءً على الحجوزات)
        [HttpGet]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public async Task<IActionResult> GetConversations()
        {
            var currentUserId = HttpContext.Session.GetInt32("UserId");
            var currentRole = (HttpContext.Session.GetString("UserRole") ?? string.Empty).Trim().ToLowerInvariant();

            if (currentUserId == null)
                return Unauthorized(new { ok = false, message = "يجب تسجيل الدخول أولاً." });

            if (currentRole is not ("patient" or "doctor"))
                return Ok(new { ok = true, currentUserId, currentRole, conversations = Array.Empty<object>() });

            var peerIds = currentRole == "patient"
                ? await _db.AppointmentRecords.AsNoTracking()
                    .Where(a => a.PatientUserId == currentUserId.Value && a.DoctorUserId != null && a.DoctorUserId != currentUserId.Value)
                    .Select(a => a.DoctorUserId!.Value)
                    .Distinct()
                    .ToListAsync()
                : await _db.AppointmentRecords.AsNoTracking()
                    .Where(a => a.DoctorUserId == currentUserId.Value && a.PatientUserId != null && a.PatientUserId != currentUserId.Value)
                    .Select(a => a.PatientUserId!.Value)
                    .Distinct()
                    .ToListAsync();

            var expectedPeerRole = currentRole == "patient" ? "doctor" : "patient";
            var peers = await _db.UserAccounts.AsNoTracking()
                .Where(u => peerIds.Contains(u.Id) && u.Role.ToLower() == expectedPeerRole)
                .Select(u => new { u.Id, u.FullName, u.Role })
                .ToListAsync();

            var keys = peers.Select(p => BuildConversationKey(currentUserId, p.Id)).ToList();
            var latestMessages = await _db.ChatMessageRecords.AsNoTracking()
                .Where(m => keys.Contains(m.ConversationKey))
                .GroupBy(m => m.ConversationKey)
                .Select(g => g.OrderByDescending(m => m.Id).First())
                .ToListAsync();

            var list = peers.Select(p =>
            {
                var key = BuildConversationKey(currentUserId, p.Id);
                var last = latestMessages.FirstOrDefault(m => m.ConversationKey == key);
                return new
                {
                    peerId = p.Id,
                    peerName = p.FullName,
                    peerRole = p.Role,
                    lastMessage = last?.MessageType == "audio" ? "رسالة صوتية" : (last?.TextContent ?? string.Empty),
                    lastSentAt = last?.SentAt
                };
            })
            .OrderByDescending(x => x.lastSentAt ?? DateTime.MinValue)
            .ToList();

            return Ok(new { ok = true, currentUserId, currentRole, conversations = list });
        }

        // جلب الرسائل الأحدث في محادثة محددة
        [HttpGet]
        public async Task<IActionResult> GetChatMessages(int? peerId, int afterId = 0)
        {
            var currentUserId = HttpContext.Session.GetInt32("UserId");

            if (currentUserId == null)
                return Unauthorized(new { ok = false, message = "يجب تسجيل الدخول أولاً." });

            if (peerId == null || peerId <= 0)
                return BadRequest(new { ok = false, message = "رقم الطرف الآخر غير صحيح." });

            if (afterId < 0)
                afterId = 0;

            var allowed = await CanUsersChatAsync(currentUserId.Value, peerId.Value);

            if (!allowed)
                return Forbid();

            var key = BuildConversationKey(currentUserId, peerId);

            var messages = await _db.ChatMessageRecords
                .AsNoTracking()
                .Where(m => m.ConversationKey == key && m.Id > afterId)
                .OrderBy(m => m.Id)
                .Select(m => new
                {
                    m.Id,
                    m.SenderId,
                    m.SenderName,
                    m.SenderRole,
                    m.ReceiverId,
                    m.MessageType,
                    m.TextContent,
                    m.AudioUrl,
                    m.AudioDurationSec,
                    m.SentAt
                })
                .ToListAsync();

            return Ok(new { ok = true, messages });
        }

        // إرسال رسالة نصية
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SendTextMessage(
            [FromBody] SendTextMessageInputModel? input)
        {
            var senderId = HttpContext.Session.GetInt32("UserId");

            if (senderId == null)
                return Unauthorized(new { ok = false, message = "يجب تسجيل الدخول أولاً." });

            if (input == null)
                return BadRequest(new { ok = false, message = "بيانات الرسالة غير صحيحة." });

            if (input.ReceiverId == null || input.ReceiverId <= 0)
                return BadRequest(new { ok = false, message = "يجب تحديد مستلم الرسالة." });

            var text = (input.Text ?? string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(text))
                return BadRequest(new { ok = false, message = "نص الرسالة فارغ." });

            if (text.Length > 5000)
                return BadRequest(new { ok = false, message = "الرسالة أطول من الحد المسموح." });

            var allowed = await CanUsersChatAsync(senderId.Value, input.ReceiverId.Value);

            if (!allowed)
                return Forbid();

            var record = new ChatMessageRecord
            {
                ConversationKey = BuildConversationKey(senderId, input.ReceiverId),
                SenderId = senderId.Value,
                SenderName = HttpContext.Session.GetString("UserName") ?? "مستخدم شفاء",
                SenderRole = HttpContext.Session.GetString("UserRole") ?? "patient",
                ReceiverId = input.ReceiverId.Value,
                MessageType = "text",
                TextContent = text,
                SentAt = DateTime.UtcNow
            };

            _db.ChatMessageRecords.Add(record);
            await _db.SaveChangesAsync();

            return Ok(new
            {
                ok = true,
                message = new
                {
                    record.Id,
                    record.SenderId,
                    record.SenderName,
                    record.SenderRole,
                    record.ReceiverId,
                    record.MessageType,
                    record.TextContent,
                    record.SentAt
                }
            });
        }

        // رفع رسالة صوتية وحفظ رابطها في قاعدة البيانات
        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(11 * 1024 * 1024)]
        public async Task<IActionResult> UploadAudioMessage(
            IFormFile? audioFile,
            int? receiverId,
            int? durationSec)
        {
            var senderId = HttpContext.Session.GetInt32("UserId");

            if (senderId == null)
                return Unauthorized(new { ok = false, message = "يجب تسجيل الدخول أولاً." });

            if (receiverId == null || receiverId <= 0)
                return BadRequest(new { ok = false, message = "يجب تحديد مستلم الرسالة." });

            var allowed = await CanUsersChatAsync(senderId.Value, receiverId.Value);

            if (!allowed)
                return Forbid();

            if (audioFile == null || audioFile.Length == 0)
                return BadRequest(new { ok = false, message = "لم يتم استلام ملف صوتي." });

            // الحد الأقصى لحجم الملف 10 ميجابايت
            if (audioFile.Length > 10 * 1024 * 1024)
                return BadRequest(new { ok = false, message = "حجم التسجيل يتجاوز 10 ميجابايت." });

            // التحقق من نوع الملف المسموح
            var allowedTypes = new Dictionary<string, string>
            {
                ["audio/webm"] = ".webm",
                ["audio/ogg"] = ".ogg",
                ["audio/wav"] = ".wav",
                ["audio/x-wav"] = ".wav",
                ["audio/mpeg"] = ".mp3",
                ["audio/mp4"] = ".m4a"
            };

            var rawContentType = (audioFile.ContentType ?? string.Empty).Trim();
            var contentType = rawContentType.Split(';')[0].Trim().ToLowerInvariant();

            if (!allowedTypes.TryGetValue(contentType, out var extension))
                return BadRequest(new { ok = false, message = "صيغة الملف الصوتي غير مدعومة." });

            if (durationSec.HasValue && (durationSec.Value < 0 || durationSec.Value > 3600))
                return BadRequest(new { ok = false, message = "مدة التسجيل غير صحيحة." });

            // تحديد مسار مجلد الملفات الصوتية
            var webRoot = _env.WebRootPath;

            if (string.IsNullOrWhiteSpace(webRoot))
                webRoot = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");

            var uploadsFolder = Path.Combine(webRoot, "uploads", "audio");
            Directory.CreateDirectory(uploadsFolder);

            // إنشاء اسم عشوائي للملف بدل استخدام اسم الملف الأصلي
            var safeFileName = $"{Guid.NewGuid():N}{extension}";
            var fullPath = Path.Combine(uploadsFolder, safeFileName);
            var audioUrl = $"/uploads/audio/{safeFileName}";

            try
            {
                await using (var stream = new FileStream(
                    fullPath,
                    FileMode.CreateNew,
                    FileAccess.Write,
                    FileShare.None))
                {
                    await audioFile.CopyToAsync(stream, HttpContext.RequestAborted);
                }

                var record = new ChatMessageRecord
                {
                    ConversationKey = BuildConversationKey(senderId, receiverId),
                    SenderId = senderId.Value,
                    SenderName = HttpContext.Session.GetString("UserName") ?? "مستخدم شفاء",
                    SenderRole = HttpContext.Session.GetString("UserRole") ?? "patient",
                    ReceiverId = receiverId.Value,
                    MessageType = "audio",
                    AudioUrl = audioUrl,
                    AudioDurationSec = durationSec,
                    SentAt = DateTime.UtcNow
                };

                _db.ChatMessageRecords.Add(record);
                await _db.SaveChangesAsync();

                return Ok(new
                {
                    ok = true,
                    message = new
                    {
                        record.Id,
                        record.SenderId,
                        record.SenderName,
                        record.SenderRole,
                        record.ReceiverId,
                        record.MessageType,
                        record.AudioUrl,
                        record.AudioDurationSec,
                        record.SentAt
                    }
                });
            }
            catch
            {
                // حذف الملف لو فشل حفظ الرسالة في قاعدة البيانات
                if (System.IO.File.Exists(fullPath))
                    System.IO.File.Delete(fullPath);

                throw;
            }
        }
    }
}
