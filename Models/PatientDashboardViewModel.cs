using SHIFAA.Data;

namespace SHIFAA.Models
{
    /// <summary>
    /// نموذج عرض لوحة المريض: المواعيد، الروشتات، الملف الطبي، إعدادات الحساب، والتنبيهات.
    /// </summary>
    public class PatientDashboardViewModel
    {
        public string PatientDisplayName { get; set; } = "مستخدم شفاء";
        public List<AppointmentRecord> Appointments { get; set; } = new();
        public List<PrescriptionRecord> Prescriptions { get; set; } = new();
        public Dictionary<int, int> DoctorProfileIds { get; set; } = new();
        public UserAccount? PatientAccount { get; set; }
        public PatientMedicalRecord? MedicalRecord { get; set; }
        public List<ModerationActionRecord> ActiveWarnings { get; set; } = new();
    }
}
