namespace SHIFAA.Models
{
    /// <summary>
    /// نموذج استقبال تعديل البيانات المهنية للطبيب من إعدادات لوحة الطبيب.
    /// </summary>
    public class DoctorProfileInputModel
    {
        public string? Specialty { get; set; }
        public int ExperienceYears { get; set; }
        public decimal ConsultationFee { get; set; }
        public string? HospitalName { get; set; }
        public string? ClinicName { get; set; }
        public string? ClinicAddress { get; set; }
        public string? Bio { get; set; }
    }
}
