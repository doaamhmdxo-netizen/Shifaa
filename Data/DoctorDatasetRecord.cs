using System;

namespace SHIFAA.Data
{
    // Dataset records are imported reference data, not registered Shifaa user accounts.
    public class DoctorDatasetRecord
    {
        public int Id { get; set; }
        public string SourceRecordId { get; set; } = string.Empty;
        public string? ScraperOrder { get; set; }
        public string? Specialization { get; set; }
        public decimal? ConsultationFeeEGP { get; set; }
        public decimal? AverageRating { get; set; }
        public int? WaitingTimeMinutes { get; set; }
        public string? ClinicLocation { get; set; }
        public int? ReviewCount { get; set; }
        public int? ProfileViews { get; set; }
        public int? SourcePage { get; set; }
        public string? DataQualityNotes { get; set; }
        public DateTime ImportedAtUtc { get; set; }
    }
}
