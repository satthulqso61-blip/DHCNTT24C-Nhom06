using ClinicHub.Domain.Entities;
using ClinicHub.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClinicHub.Infrastructure.Persistence.Configurations;

public sealed class CheckInTokenConfiguration : IEntityTypeConfiguration<CheckInToken>
{
    public void Configure(EntityTypeBuilder<CheckInToken> builder)
    {
        builder.ToTable("CheckInTokens");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();

        builder.Property(x => x.AppointmentId).IsRequired();

        builder.Property(x => x.TokenHash)
            .IsRequired()
            .HasMaxLength(128);

        builder.Property(x => x.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(24)
            .HasDefaultValue(CheckInTokenStatus.Active);

        builder.Property(x => x.ValidFrom).IsRequired();
        builder.Property(x => x.ExpiresAt).IsRequired();
        builder.Property(x => x.UsedAt);
        builder.Property(x => x.UsedByStaffId);

        builder.Property(x => x.CreatedAt).IsRequired();
        builder.Property(x => x.UpdatedAt);
        builder.Property(x => x.IsDeleted).IsRequired().HasDefaultValue(false);
        builder.Property(x => x.DeletedAt);

        builder.Property<uint>("RowVersion").IsRowVersion();

        builder.HasOne(x => x.Appointment)
            .WithMany(a => a.CheckInTokens)
            .HasForeignKey(x => x.AppointmentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => x.TokenHash)
            .IsUnique()
            .HasDatabaseName("UX_CheckInTokens_TokenHash");

        builder.HasIndex(x => x.AppointmentId)
            .IsUnique()
            .HasFilter("\"Status\" = 'Active' AND \"IsDeleted\" = false")
            .HasDatabaseName("UX_CheckInTokens_AppointmentId_Active");

        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}
