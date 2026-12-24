using SHIFAA.Data;

namespace SHIFAA.Models
{
    /// <summary>
    /// نموذج عرض لوحة متابعة الطبيب: يجمع المواعيد، الوصفات، التقييمات، ملفات المرضى الطبية، والملف المهني.
    /// </summary>
    public class DoctorDashboardViewModel
    {
        public string DoctorDisplayName { get; set; } = string.Empty;
        public int? DoctorUserId { get; set; }
        public DoctorProfile? DoctorProfile { get; set; }
        public List<AppointmentRecord> Appointments { get; set; } = new();
        public List<PrescriptionRecord> Prescriptions { get; set; } = new();
        public List<DoctorReviewRecord> Reviews { get; set; } = new();
        public int ReviewCount { get; set; }
        public double AverageRating { get; set; }
        public Dictionary<int, PatientMedicalRecord> PatientMedicalRecords { get; set; } = new();
        public List<ModerationActionRecord> ActiveWarnings { get; set; } = new();
    }
}
