using SHIFAA.Data;

namespace SHIFAA.Models
{
    /// <summary>
    /// نموذج عرض لوحة إدارة النظام (الأدمن): الإحصائيات، المستخدمين، الرقابة، الطلبات، والتقارير.
    /// </summary>
    public class AdminOverviewViewModel
    {
        public string AdminDisplayName { get; set; } = "مسؤول النظام";
        public int? CurrentAdminId { get; set; }
        public int TotalUsers { get; set; }
        public int TotalAppointments { get; set; }
        public int TotalPrescriptions { get; set; }
        public List<SupportMessageRecord> SupportMessages { get; set; } = new();
        public List<DoctorProfile> Doctors { get; set; } = new();
        public List<UserAccount> Patients { get; set; } = new();
        public List<AppointmentRecord> Appointments { get; set; } = new();
        public List<ModerationActionRecord> ModerationLogs { get; set; } = new();
        public List<DoctorReviewRecord> Reviews { get; set; } = new();
        public List<PrescriptionRecord> Prescriptions { get; set; } = new();
        public List<PharmacyOrderRecord> PharmacyOrders { get; set; } = new();
        public int CompletedPct { get; set; }
        public int UpcomingPct { get; set; }
        public int CancelledPct { get; set; }
        public List<string> ChartLabelsAr { get; set; } = new();
        public List<string> ChartLabelsEn { get; set; } = new();
        public List<int> ChartCounts { get; set; } = new();
    }
}
