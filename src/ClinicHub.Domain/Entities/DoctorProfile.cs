using ClinicHub.Domain.Common;

namespace ClinicHub.Domain.Entities;

/// <summary>
/// Represents professional metadata for a user with the DOCTOR role.
/// </summary>
public sealed class DoctorProfile : AuditableEntity
{
    private DoctorProfile()
    {
    }

    public long UserId { get; private set; }
    public long SpecialtyId { get; private set; }
    public string Degree { get; private set; } = string.Empty;
    public int ExperienceYears { get; private set; }
    public string? Bio { get; private set; }

    public User? User { get; private set; }

    public static DoctorProfile Create(
        long userId,
        long specialtyId,
        string degree,
        int experienceYears,
        string? bio,
        DateTimeOffset utcNow)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(degree);
        if (specialtyId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(specialtyId), "SpecialtyId must be positive.");
        }

        if (experienceYears < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(experienceYears), "ExperienceYears cannot be negative.");
        }

        var profile = new DoctorProfile
        {
            UserId = userId,
            SpecialtyId = specialtyId,
            Degree = degree.Trim(),
            ExperienceYears = experienceYears,
            Bio = string.IsNullOrWhiteSpace(bio) ? null : bio.Trim()
        };

        profile.SetCreatedAudit(utcNow);
        return profile;
    }

    public void Update(long specialtyId, string degree, int experienceYears, string? bio, DateTimeOffset utcNow)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(degree);
        if (specialtyId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(specialtyId), "SpecialtyId must be positive.");
        }

        if (experienceYears < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(experienceYears), "ExperienceYears cannot be negative.");
        }

        SpecialtyId = specialtyId;
        Degree = degree.Trim();
        ExperienceYears = experienceYears;
        Bio = string.IsNullOrWhiteSpace(bio) ? null : bio.Trim();
        SetUpdatedAudit(utcNow);
    }
}
