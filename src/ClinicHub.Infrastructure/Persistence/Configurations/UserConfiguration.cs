using ClinicHub.Domain.Entities;
using ClinicHub.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClinicHub.Infrastructure.Persistence.Configurations;

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();

        builder.Property(x => x.FullName)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(x => x.Email)
            .IsRequired()
            .HasMaxLength(256);

        builder.Property(x => x.Phone)
            .HasMaxLength(20);

        builder.Property(x => x.PasswordHash)
            .IsRequired()
            .HasMaxLength(512);

        builder.Property(x => x.AvatarUrl)
            .HasMaxLength(500);

        builder.Property(x => x.Address)
            .HasMaxLength(300);

        builder.Property(x => x.Gender)
            .HasConversion<string>()
            .HasMaxLength(16);

        builder.Property(x => x.DateOfBirth);

        builder.Property(x => x.Role)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(24);

        builder.Property(x => x.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(24);

        builder.Property(x => x.LateCancelCount)
            .IsRequired()
            .HasDefaultValue(0);

        builder.Property(x => x.LastLateCancelAt);
        builder.Property(x => x.BookingLockedUntil);
        builder.Property(x => x.CreatedAt).IsRequired();
        builder.Property(x => x.UpdatedAt);
        builder.Property(x => x.IsDeleted).IsRequired().HasDefaultValue(false);
        builder.Property(x => x.DeletedAt);

        // PostgreSQL system column xmin as optimistic concurrency token
        builder.Property<uint>("RowVersion").IsRowVersion();

        builder.HasIndex(x => x.Email)
            .IsUnique()
            .HasFilter("\"IsDeleted\" = false")
            .HasDatabaseName("UX_Users_Email");

        builder.HasIndex(x => x.BookingLockedUntil)
            .HasDatabaseName("IX_Users_BookingLockedUntil");

        builder.HasIndex(x => new { x.Role, x.Status })
            .HasDatabaseName("IX_Users_Role_Status");

        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}
