using ClinicHub.Domain.Common;
using ClinicHub.Domain.Enums;

namespace ClinicHub.Domain.Entities;

/// <summary>
/// Represents an application user (Patient, Doctor, or Admin) with late-cancellation lock state.
/// </summary>
public sealed class User : AuditableEntity
{
    private readonly List<RefreshToken> _refreshTokens = [];

    private User()
    {
    }

    public string FullName { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string? Phone { get; private set; }
    public string PasswordHash { get; private set; } = string.Empty;
    public string? AvatarUrl { get; private set; }
    public string? Address { get; private set; }
    public Gender? Gender { get; private set; }
    public DateOnly? DateOfBirth { get; private set; }
    public UserRole Role { get; private set; }
    public UserStatus Status { get; private set; }
    public int LateCancelCount { get; private set; }
    public DateTimeOffset? LastLateCancelAt { get; private set; }
    public DateTimeOffset? BookingLockedUntil { get; private set; }

    public DoctorProfile? DoctorProfile { get; private set; }
    public IReadOnlyCollection<RefreshToken> RefreshTokens => _refreshTokens.AsReadOnly();

    public static User Create(
        string fullName,
        string email,
        string passwordHash,
        UserRole role,
        DateTimeOffset utcNow,
        string? phone = null,
        string? avatarUrl = null,
        string? address = null,
        Gender? gender = null,
        DateOnly? dateOfBirth = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fullName);
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        ArgumentException.ThrowIfNullOrWhiteSpace(passwordHash);

        var user = new User
        {
            FullName = fullName.Trim(),
            Email = email.Trim().ToLowerInvariant(),
            Phone = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim(),
            PasswordHash = passwordHash,
            AvatarUrl = string.IsNullOrWhiteSpace(avatarUrl) ? null : avatarUrl.Trim(),
            Address = string.IsNullOrWhiteSpace(address) ? null : address.Trim(),
            Gender = gender,
            DateOfBirth = dateOfBirth,
            Role = role,
            Status = UserStatus.ACTIVE,
            LateCancelCount = 0
        };

        user.SetCreatedAudit(utcNow);
        return user;
    }

    public void UpdateProfile(
        string fullName,
        string? phone,
        string? avatarUrl,
        string? address,
        Gender? gender,
        DateOnly? dateOfBirth,
        DateTimeOffset utcNow)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fullName);

        FullName = fullName.Trim();
        Phone = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim();
        AvatarUrl = string.IsNullOrWhiteSpace(avatarUrl) ? null : avatarUrl.Trim();
        Address = string.IsNullOrWhiteSpace(address) ? null : address.Trim();
        Gender = gender;
        DateOfBirth = dateOfBirth;
        SetUpdatedAudit(utcNow);
    }

    public void ChangePassword(string newPasswordHash, DateTimeOffset utcNow)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(newPasswordHash);
        PasswordHash = newPasswordHash;
        SetUpdatedAudit(utcNow);
    }

    public void SetStatus(UserStatus status, bool unlockBooking, DateTimeOffset utcNow)
    {
        Status = status;
        if (status == UserStatus.ACTIVE && unlockBooking)
        {
            LateCancelCount = 0;
            LastLateCancelAt = null;
            BookingLockedUntil = null;
        }

        SetUpdatedAudit(utcNow);
    }

    /// <summary>
    /// Increments late cancellation counter and locks new bookings for 7 days once threshold (3) is reached.
    /// Counter resets if the previous late cancellation occurred more than 30 days ago.
    /// </summary>
    public void IncrementLateCancelCount(
        DateTimeOffset utcNow,
        int threshold = 3,
        int lockDays = 7,
        int rollingWindowDays = 30)
    {
        if (LastLateCancelAt.HasValue && (utcNow - LastLateCancelAt.Value) > TimeSpan.FromDays(rollingWindowDays))
        {
            LateCancelCount = 1;
        }
        else
        {
            LateCancelCount += 1;
        }

        LastLateCancelAt = utcNow;

        if (LateCancelCount >= threshold)
        {
            BookingLockedUntil = utcNow.AddDays(lockDays);
        }

        SetUpdatedAudit(utcNow);
    }

    public bool IsBookingLocked(DateTimeOffset utcNow) =>
        BookingLockedUntil.HasValue && BookingLockedUntil.Value > utcNow;

    public void AttachDoctorProfile(DoctorProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        if (Role != UserRole.DOCTOR)
        {
            throw new InvalidOperationException("Only users with DOCTOR role can have a DoctorProfile.");
        }

        DoctorProfile = profile;
    }
}
