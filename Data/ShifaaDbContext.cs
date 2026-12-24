using Microsoft.EntityFrameworkCore;

namespace SHIFAA.Data
{
    public class ShifaaDbContext : DbContext
    {
        public ShifaaDbContext(DbContextOptions<ShifaaDbContext> options)
            : base(options)
        {
        }

        public DbSet<UserAccount> UserAccounts => Set<UserAccount>();
        public DbSet<DoctorProfile> DoctorProfiles => Set<DoctorProfile>();
        public DbSet<AppointmentRecord> AppointmentRecords => Set<AppointmentRecord>();
        public DbSet<PrescriptionRecord> PrescriptionRecords => Set<PrescriptionRecord>();
        public DbSet<SupportMessageRecord> SupportMessageRecords => Set<SupportMessageRecord>();
        public DbSet<AdminInvite> AdminInvites => Set<AdminInvite>();
        public DbSet<ChatMessageRecord> ChatMessageRecords => Set<ChatMessageRecord>();
        public DbSet<DoctorDatasetRecord> DoctorDatasetRecords => Set<DoctorDatasetRecord>();
        public DbSet<ModerationActionRecord> ModerationActionRecords => Set<ModerationActionRecord>();
        public DbSet<DoctorReviewRecord> DoctorReviewRecords => Set<DoctorReviewRecord>();
        public DbSet<PatientMedicalRecord> PatientMedicalRecords => Set<PatientMedicalRecord>();
        public DbSet<PharmacyOrderRecord> PharmacyOrderRecords => Set<PharmacyOrderRecord>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<DoctorProfile>()
                .Property(d => d.ConsultationFee)
                .HasColumnType("decimal(10,2)");

            modelBuilder.Entity<AdminInvite>()
                .HasIndex(i => i.Token)
                .IsUnique();

            // Imported doctor dataset is kept separate from registered DoctorProfiles.
            modelBuilder.Entity<DoctorDatasetRecord>()
                .Property(d => d.SourceRecordId)
                .HasMaxLength(50)
                .IsRequired();

            modelBuilder.Entity<DoctorDatasetRecord>()
                .HasIndex(d => d.SourceRecordId)
                .IsUnique();

            modelBuilder.Entity<DoctorDatasetRecord>()
                .Property(d => d.ScraperOrder)
                .HasMaxLength(50);

            modelBuilder.Entity<DoctorDatasetRecord>()
                .Property(d => d.Specialization)
                .HasMaxLength(150);

            modelBuilder.Entity<DoctorDatasetRecord>()
                .Property(d => d.ConsultationFeeEGP)
                .HasColumnType("decimal(10,2)");

            modelBuilder.Entity<DoctorDatasetRecord>()
                .Property(d => d.AverageRating)
                .HasColumnType("decimal(3,2)");

            modelBuilder.Entity<DoctorDatasetRecord>()
                .Property(d => d.ClinicLocation)
                .HasMaxLength(300);

            modelBuilder.Entity<DoctorDatasetRecord>()
                .Property(d => d.DataQualityNotes)
                .HasMaxLength(1000);

            modelBuilder.Entity<DoctorDatasetRecord>()
                .Property(d => d.ImportedAtUtc)
                .HasDefaultValueSql("GETUTCDATE()");

            modelBuilder.Entity<ChatMessageRecord>()
                .HasIndex(m => m.ConversationKey);

            modelBuilder.Entity<UserAccount>()
                .Property(u => u.Email)
                .HasMaxLength(256);

            modelBuilder.Entity<UserAccount>()
                .Property(u => u.PhoneNumber)
                .HasMaxLength(32);

            modelBuilder.Entity<UserAccount>()
                .Property(u => u.AccountStatus)
                .HasMaxLength(32)
                .HasDefaultValue("نشط");

            modelBuilder.Entity<UserAccount>()
                .Property(u => u.ModerationReason)
                .HasMaxLength(500);

            modelBuilder.Entity<UserAccount>()
                .HasIndex(u => u.Email)
                .IsUnique();

            modelBuilder.Entity<UserAccount>()
                .HasIndex(u => u.PhoneNumber)
                .IsUnique();

            modelBuilder.Entity<AppointmentRecord>()
                .HasIndex(a => a.PatientUserId);

            modelBuilder.Entity<AppointmentRecord>()
                .HasIndex(a => a.DoctorUserId);

            modelBuilder.Entity<AppointmentRecord>()
                .HasIndex(a => new { a.DoctorUserId, a.AppointmentAt })
                .IsUnique()
                .HasFilter("[DoctorUserId] IS NOT NULL AND [AppointmentAt] IS NOT NULL");

            modelBuilder.Entity<PrescriptionRecord>()
                .HasIndex(p => p.PatientUserId);

            modelBuilder.Entity<PrescriptionRecord>()
                .HasIndex(p => p.DoctorUserId);

            modelBuilder.Entity<ModerationActionRecord>()
                .Property(m => m.ActionType)
                .HasMaxLength(32);

            modelBuilder.Entity<ModerationActionRecord>()
                .Property(m => m.Reason)
                .HasMaxLength(500);

            modelBuilder.Entity<ModerationActionRecord>()
                .HasIndex(m => m.TargetUserId);

            modelBuilder.Entity<ModerationActionRecord>()
                .HasOne(m => m.TargetUser)
                .WithMany()
                .HasForeignKey(m => m.TargetUserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<DoctorReviewRecord>()
                .Property(r => r.Comment)
                .HasMaxLength(1000);

            modelBuilder.Entity<DoctorReviewRecord>()
                .HasIndex(r => r.DoctorProfileId);

            modelBuilder.Entity<DoctorReviewRecord>()
                .HasIndex(r => new { r.DoctorUserId, r.PatientUserId })
                .IsUnique();

            modelBuilder.Entity<UserAccount>()
                .Property(u => u.DateOfBirth)
                .HasMaxLength(32);

            modelBuilder.Entity<UserAccount>()
                .Property(u => u.Gender)
                .HasMaxLength(32);

            modelBuilder.Entity<UserAccount>()
                .Property(u => u.City)
                .HasMaxLength(100);

            modelBuilder.Entity<PatientMedicalRecord>()
                .HasIndex(m => m.PatientUserId)
                .IsUnique();

            modelBuilder.Entity<PatientMedicalRecord>()
                .Property(m => m.HeightCm).HasColumnType("decimal(5,2)");
            modelBuilder.Entity<PatientMedicalRecord>()
                .Property(m => m.WeightKg).HasColumnType("decimal(5,2)");
            modelBuilder.Entity<PatientMedicalRecord>()
                .Property(m => m.BodyTemperatureC).HasColumnType("decimal(4,1)");
            modelBuilder.Entity<PatientMedicalRecord>()
                .Property(m => m.OxygenSaturationPercent).HasColumnType("decimal(5,2)");
            modelBuilder.Entity<PatientMedicalRecord>()
                .Property(m => m.BloodGlucoseMgDl).HasColumnType("decimal(6,2)");

            modelBuilder.Entity<PharmacyOrderRecord>()
                .HasIndex(o => o.PatientUserId);
        }
    }

    public class AdminInvite
    {
        public int Id { get; set; }
        public string Token { get; set; } = string.Empty;
        public string? InvitedEmail { get; set; }
        public DateTime ExpiresAt { get; set; }
        public bool IsUsed { get; set; } = false;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

    public class ChatMessageRecord
    {
        public int Id { get; set; }
        public string ConversationKey { get; set; } = string.Empty;
        public int? SenderId { get; set; }
        public string SenderName { get; set; } = string.Empty;
        public string SenderRole { get; set; } = "patient";
        public int? ReceiverId { get; set; }
        public string MessageType { get; set; } = "text";
        public string? TextContent { get; set; }
        public string? AudioUrl { get; set; }
        public int? AudioDurationSec { get; set; }
        public DateTime SentAt { get; set; } = DateTime.UtcNow;
    }

    public class UserAccount
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public string Role { get; set; } = "patient";
        public string AccountStatus { get; set; } = "نشط";
        public string? ModerationReason { get; set; }
        public DateTime? SuspendedUntilUtc { get; set; }
        public int WarningCount { get; set; } = 0;
        public string? DateOfBirth { get; set; }
        public string? Gender { get; set; }
        public string? City { get; set; }
        public bool EmailNotifications { get; set; } = true;
        public bool SmsNotifications { get; set; } = false;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

    public class PatientMedicalRecord
    {
        public int Id { get; set; }
        public int PatientUserId { get; set; }
        public string? BloodType { get; set; }
        public decimal? HeightCm { get; set; }
        public decimal? WeightKg { get; set; }
        public int? BloodPressureSystolic { get; set; }
        public int? BloodPressureDiastolic { get; set; }
        public int? HeartRateBpm { get; set; }
        public decimal? BodyTemperatureC { get; set; }
        public decimal? OxygenSaturationPercent { get; set; }
        public decimal? BloodGlucoseMgDl { get; set; }
        public string? MeasurementDate { get; set; }
        public string? Allergies { get; set; }
        public string? ChronicConditions { get; set; }
        public string? Surgeries { get; set; }
        public string? Medications { get; set; }
        public string? EmergencyName { get; set; }
        public string? EmergencyRelationship { get; set; }
        public string? EmergencyPhone { get; set; }
        public string? Notes { get; set; }
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }

    public class PharmacyOrderRecord
    {
        public int Id { get; set; }
        public int? PatientUserId { get; set; }
        public string PatientName { get; set; } = string.Empty;
        public string PharmacyName { get; set; } = string.Empty;
        public string? PrescriptionFileName { get; set; }
        public string? StoredFileName { get; set; }
        public string? FileContentType { get; set; }
        public string DeliveryAddress { get; set; } = string.Empty;
        public string DeliveryPhone { get; set; } = string.Empty;
        public string? Notes { get; set; }
        public string Status { get; set; } = "بانتظار مراجعة الصيدلية";
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

    public class ModerationActionRecord
    {
        public int Id { get; set; }
        public int TargetUserId { get; set; }
        public UserAccount? TargetUser { get; set; }
        public string TargetName { get; set; } = string.Empty;
        public string TargetRole { get; set; } = string.Empty;
        public int? AdminUserId { get; set; }
        public string AdminName { get; set; } = string.Empty;
        public string ActionType { get; set; } = string.Empty;
        public string Reason { get; set; } = string.Empty;
        public int? DurationDays { get; set; }
        public DateTime? ExpiresAtUtc { get; set; }
        public bool IsAcknowledged { get; set; } = false;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

    public class DoctorReviewRecord
    {
        public int Id { get; set; }
        public int DoctorProfileId { get; set; }
        public int DoctorUserId { get; set; }
        public int PatientUserId { get; set; }
        public string PatientName { get; set; } = string.Empty;
        public string DoctorName { get; set; } = string.Empty;
        public int Rating { get; set; }
        public string? Comment { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }

    public class DoctorProfile
    {
        public int Id { get; set; }
        public int UserAccountId { get; set; }
        public UserAccount? UserAccount { get; set; }
        public string Specialty { get; set; } = string.Empty;
        public string LicenseNumber { get; set; } = string.Empty;
        public int ExperienceYears { get; set; }
        public decimal ConsultationFee { get; set; }
        public string? HospitalName { get; set; }
        public string ClinicName { get; set; } = string.Empty;
        public string ClinicAddress { get; set; } = string.Empty;
        public string? Bio { get; set; }
    }

    public class AppointmentRecord
    {
        public int Id { get; set; }
        public int? PatientUserId { get; set; }
        public int? DoctorUserId { get; set; }
        public string PatientName { get; set; } = string.Empty;
        public string? PatientPhone { get; set; }
        public string? DoctorName { get; set; }
        public string AppointmentTime { get; set; } = string.Empty;
        public DateTime? AppointmentAt { get; set; }
        public string VisitType { get; set; } = "كشف جديد";
        public string Status { get; set; } = "بانتظار التأكيد";
        public string? Notes { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

    public class PrescriptionRecord
    {
        public int Id { get; set; }
        public int? PatientUserId { get; set; }
        public int? DoctorUserId { get; set; }
        public string PatientName { get; set; } = string.Empty;
        public string DoctorName { get; set; } = string.Empty;
        public string Details { get; set; } = string.Empty;
        public string Status { get; set; } = "تم إصدارها";
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

    public class SupportMessageRecord
    {
        public int Id { get; set; }
        public string SenderName { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string Role { get; set; } = "patient";
        public string Source { get; set; } = "واجهة شفاء";
        public string Kind { get; set; } = "استفسار";
        public string Subject { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string Status { get; set; } = "جديدة";
        public string? Reply { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
