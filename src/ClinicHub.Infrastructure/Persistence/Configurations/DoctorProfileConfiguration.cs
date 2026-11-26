using ClinicHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClinicHub.Infrastructure.Persistence.Configurations;

public sealed class DoctorProfileConfiguration : IEntityTypeConfiguration<DoctorProfile>
{
    public void Configure(EntityTypeBuilder<DoctorProfile> builder)
    {
        builder.ToTable("DoctorProfiles");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();

        builder.Property(x => x.UserId).IsRequired();
        builder.Property(x => x.SpecialtyId).IsRequired();

        builder.Property(x => x.Degree)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(x => x.ExperienceYears)
            .IsRequired();

        builder.Property(x => x.Bio)
            .HasMaxLength(2000);

        builder.Property(x => x.CreatedAt).IsRequired();
        builder.Property(x => x.UpdatedAt);
        builder.Property(x => x.IsDeleted).IsRequired().HasDefaultValue(false);
        builder.Property(x => x.DeletedAt);

        builder.HasOne(x => x.User)
            .WithOne(u => u.DoctorProfile)
            .HasForeignKey<DoctorProfile>(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => x.UserId)
            .IsUnique()
            .HasFilter("\"IsDeleted\" = false")
            .HasDatabaseName("UX_DoctorProfiles_UserId");

        builder.HasIndex(x => x.SpecialtyId)
            .HasDatabaseName("IX_DoctorProfiles_SpecialtyId");

        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}
