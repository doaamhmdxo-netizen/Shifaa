namespace SHIFAA.Models
{
    /// <summary>
    /// نموذج استقبال قرارات الرقابة الإدارية (تحذير / إيقاف مؤقت / حظر / تفعيل) من لوحة الأدمن.
    /// </summary>
    public class AdminModerationInputModel
    {
        public int TargetUserId { get; set; }
        public string ActionType { get; set; } = string.Empty;
        public string Reason { get; set; } = string.Empty;
        public int DurationDays { get; set; } = 7;
        public string ReturnTab { get; set; } = "doctors";
    }
}
