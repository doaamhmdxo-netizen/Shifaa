using SHIFAA.Data;

namespace SHIFAA.Models
{
    /// <summary>
    /// نموذج عرض الملف الشخصي للطبيب من منظور المريض متضمنًا التقييمات وإمكانية التقييم.
    /// </summary>
    public class DoctorPublicProfileViewModel
    {
        public string? UserName { get; set; }
        public DoctorProfile Profile { get; set; } = new();
        public List<DoctorReviewRecord> Reviews { get; set; } = new();
        public int ReviewCount { get; set; }
        public double AverageRating { get; set; }
        public bool CanReview { get; set; }
        public DoctorReviewRecord? MyReview { get; set; }
    }
}
