using ClinicHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClinicHub.Infrastructure.Persistence.Configurations;

public sealed class PrescriptionConfiguration : IEntityTypeConfiguration<Prescription>
{
    public void Configure(EntityTypeBuilder<Prescription> builder)
    {
        builder.ToTable("Prescriptions");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();

        builder.Property(x => x.MedicalRecordId).IsRequired();

        builder.Property(x => x.MedicationName)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(x => x.Dosage)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(x => x.Frequency)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(x => x.DurationDays).IsRequired();

        builder.Property(x => x.Instructions)
            .HasMaxLength(500);

        builder.Property(x => x.CreatedAt).IsRequired();
        builder.Property(x => x.UpdatedAt);
        builder.Property(x => x.IsDeleted).IsRequired().HasDefaultValue(false);
        builder.Property(x => x.DeletedAt);

        builder.HasOne(x => x.MedicalRecord)
            .WithMany(r => r.Prescriptions)
            .HasForeignKey(x => x.MedicalRecordId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => x.MedicalRecordId)
            .HasDatabaseName("IX_Prescriptions_MedicalRecordId");

        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}
