namespace SHIFAA.Models
{
    public class DoctorDirectoryViewModel
    {
        public int Id { get; set; }
        public int UserAccountId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Specialty { get; set; } = string.Empty;
        public string ClinicName { get; set; } = string.Empty;
        public string ClinicAddress { get; set; } = string.Empty;
        public decimal ConsultationFee { get; set; }
        public int ExperienceYears { get; set; }
        public double AverageRating { get; set; }
        public int ReviewCount { get; set; }
    }
}
