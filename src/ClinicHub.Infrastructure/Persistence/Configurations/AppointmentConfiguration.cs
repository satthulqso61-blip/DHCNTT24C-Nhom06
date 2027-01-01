using ClinicHub.Domain.Entities;
using ClinicHub.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClinicHub.Infrastructure.Persistence.Configurations;

public sealed class AppointmentConfiguration : IEntityTypeConfiguration<Appointment>
{
    public void Configure(EntityTypeBuilder<Appointment> builder)
    {
        builder.ToTable("Appointments");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();

        builder.Property(x => x.AppointmentCode)
            .IsRequired()
            .HasMaxLength(32);

        builder.Property(x => x.PatientId).IsRequired();
        builder.Property(x => x.DoctorId).IsRequired();
        builder.Property(x => x.ScheduleSlotId);
        builder.Property(x => x.MedicalServiceId);
        builder.Property(x => x.AppointmentDate).IsRequired();
        builder.Property(x => x.StartTimeUtc).IsRequired();
        builder.Property(x => x.EndTimeUtc).IsRequired();

        builder.Property(x => x.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(24)
            .HasDefaultValue(AppointmentStatus.Confirmed);

        builder.Property(x => x.PaymentStatus)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(24)
            .HasDefaultValue(PaymentStatus.Unpaid);

        builder.Property(x => x.PaidAt);
        builder.Property(x => x.PaidConfirmedByUserId);

        builder.Property(x => x.PaymentNote)
            .HasMaxLength(500);

        builder.Property(x => x.SymptomsNote)
            .HasMaxLength(1000);

        builder.Property(x => x.CheckedInAt);
        builder.Property(x => x.CompletedAt);
        builder.Property(x => x.CancelledAt);
        builder.Property(x => x.CancelReason)
            .HasMaxLength(500);

        builder.Property(x => x.CreatedAt).IsRequired();
        builder.Property(x => x.UpdatedAt);
        builder.Property(x => x.IsDeleted).IsRequired().HasDefaultValue(false);
        builder.Property(x => x.DeletedAt);

        builder.Property<uint>("RowVersion").IsRowVersion();

        builder.HasOne(x => x.Patient)
            .WithMany()
            .HasForeignKey(x => x.PatientId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Doctor)
            .WithMany()
            .HasForeignKey(x => x.DoctorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.ScheduleSlot)
            .WithMany(s => s.Appointments)
            .HasForeignKey(x => x.ScheduleSlotId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.MedicalService)
            .WithMany()
            .HasForeignKey(x => x.MedicalServiceId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(x => x.AppointmentCode)
            .IsUnique()
            .HasDatabaseName("UX_Appointments_Code");

        builder.HasIndex(x => x.ScheduleSlotId)
            .IsUnique()
            .HasFilter("\"ScheduleSlotId\" IS NOT NULL AND \"Status\" IN ('Confirmed', 'CheckedIn') AND \"IsDeleted\" = false")
            .HasDatabaseName("UX_Appointments_ActiveSlot");

        builder.HasIndex(x => new { x.DoctorId, x.AppointmentDate, x.Status })
            .HasDatabaseName("IX_Appointments_DoctorId_AppointmentDate_Status");

        builder.HasIndex(x => new { x.PatientId, x.AppointmentDate })
            .HasDatabaseName("IX_Appointments_PatientId_AppointmentDate");

        builder.HasIndex(x => x.PaymentStatus)
            .HasDatabaseName("IX_Appointments_PaymentStatus");

        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}
