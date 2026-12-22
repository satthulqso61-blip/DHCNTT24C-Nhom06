using ClinicHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClinicHub.Infrastructure.Persistence.Configurations;

public sealed class MedicalRecordConfiguration : IEntityTypeConfiguration<MedicalRecord>
{
    public void Configure(EntityTypeBuilder<MedicalRecord> builder)
    {
        builder.ToTable("MedicalRecords");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();

        builder.Property(x => x.AppointmentId).IsRequired();
        builder.Property(x => x.PatientId).IsRequired();
        builder.Property(x => x.DoctorId).IsRequired();

        builder.Property(x => x.ChiefComplaint)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(x => x.ClinicalFindings)
            .HasMaxLength(2000);

        builder.Property(x => x.DiagnosisCode)
            .HasMaxLength(32);

        builder.Property(x => x.DiagnosisSummary)
            .IsRequired()
            .HasMaxLength(1000);

        builder.Property(x => x.TreatmentPlan)
            .IsRequired()
            .HasMaxLength(2000);

        builder.Property(x => x.DoctorNotes)
            .HasMaxLength(2000);

        builder.Property(x => x.FollowUpDate);

        builder.Property(x => x.IsFinalized)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(x => x.FinalizedAt);

        builder.Property(x => x.CreatedAt).IsRequired();
        builder.Property(x => x.UpdatedAt);
        builder.Property(x => x.IsDeleted).IsRequired().HasDefaultValue(false);
        builder.Property(x => x.DeletedAt);

        builder.Property<uint>("RowVersion").IsRowVersion();

        builder.HasOne(x => x.Appointment)
            .WithOne(a => a.MedicalRecord)
            .HasForeignKey<MedicalRecord>(x => x.AppointmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Patient)
            .WithMany()
            .HasForeignKey(x => x.PatientId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Doctor)
            .WithMany()
            .HasForeignKey(x => x.DoctorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.AppointmentId)
            .IsUnique()
            .HasFilter("\"IsDeleted\" = false")
            .HasDatabaseName("UX_MedicalRecords_AppointmentId");

        builder.HasIndex(x => new { x.PatientId, x.CreatedAt })
            .HasDatabaseName("IX_MedicalRecords_PatientId_CreatedAt");

        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}
