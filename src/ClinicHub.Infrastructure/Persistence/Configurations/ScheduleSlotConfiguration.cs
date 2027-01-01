using ClinicHub.Domain.Entities;
using ClinicHub.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClinicHub.Infrastructure.Persistence.Configurations;

public sealed class ScheduleSlotConfiguration : IEntityTypeConfiguration<ScheduleSlot>
{
    public void Configure(EntityTypeBuilder<ScheduleSlot> builder)
    {
        builder.ToTable("ScheduleSlots");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();

        builder.Property(x => x.DoctorId).IsRequired();
        builder.Property(x => x.WorkDate).IsRequired();
        builder.Property(x => x.StartTimeUtc).IsRequired();
        builder.Property(x => x.EndTimeUtc).IsRequired();

        builder.Property(x => x.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(24)
            .HasDefaultValue(ScheduleSlotStatus.Available);

        builder.Property(x => x.CreatedAt).IsRequired();
        builder.Property(x => x.UpdatedAt);
        builder.Property(x => x.IsDeleted).IsRequired().HasDefaultValue(false);
        builder.Property(x => x.DeletedAt);

        builder.Property<uint>("RowVersion").IsRowVersion();

        builder.HasOne(x => x.Doctor)
            .WithMany()
            .HasForeignKey(x => x.DoctorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.DoctorId, x.WorkDate, x.Status })
            .HasDatabaseName("IX_ScheduleSlots_DoctorId_WorkDate_Status");

        builder.HasIndex(x => new { x.DoctorId, x.StartTimeUtc, x.EndTimeUtc })
            .HasDatabaseName("IX_ScheduleSlots_DoctorId_Start_End");

        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}
