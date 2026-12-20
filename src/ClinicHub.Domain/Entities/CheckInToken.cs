using ClinicHub.Domain.Common;
using ClinicHub.Domain.Enums;

namespace ClinicHub.Domain.Entities;

/// <summary>
/// Represents a single-use HMAC-hashed QR check-in token linked to an appointment.
/// </summary>
public sealed class CheckInToken : AuditableEntity
{
    private CheckInToken()
    {
    }

    public long AppointmentId { get; private set; }
    public string TokenHash { get; private set; } = string.Empty;
    public CheckInTokenStatus Status { get; private set; }
    public DateTimeOffset ValidFrom { get; private set; }
    public DateTimeOffset ExpiresAt { get; private set; }
    public DateTimeOffset? UsedAt { get; private set; }
    public long? UsedByStaffId { get; private set; }

    public Appointment? Appointment { get; private set; }

    public static CheckInToken Create(
        long appointmentId,
        string tokenHash,
        DateTimeOffset validFrom,
        DateTimeOffset expiresAt,
        DateTimeOffset utcNow)
    {
        if (appointmentId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(appointmentId), "AppointmentId must be positive.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(tokenHash);
        if (expiresAt <= validFrom)
        {
            throw new ArgumentException("ExpiresAt must be after ValidFrom.", nameof(expiresAt));
        }

        var token = new CheckInToken
        {
            AppointmentId = appointmentId,
            TokenHash = tokenHash.Trim(),
            Status = CheckInTokenStatus.Active,
            ValidFrom = validFrom,
            ExpiresAt = expiresAt
        };

        token.SetCreatedAudit(utcNow);
        return token;
    }

    public bool IsActive => Status == CheckInTokenStatus.Active;
    public bool IsUsed => Status == CheckInTokenStatus.Used || UsedAt.HasValue;
    public bool IsExpired(DateTimeOffset utcNow) => ExpiresAt <= utcNow;

    public void MarkUsed(long staffId, DateTimeOffset utcNow)
    {
        if (staffId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(staffId), "StaffId must be positive.");
        }

        if (Status != CheckInTokenStatus.Active)
        {
            throw new InvalidOperationException($"Cannot use a check-in token in status '{Status}'.");
        }

        Status = CheckInTokenStatus.Used;
        UsedAt = utcNow;
        UsedByStaffId = staffId;
        SetUpdatedAudit(utcNow);
    }

    public void Revoke(DateTimeOffset utcNow)
    {
        if (Status != CheckInTokenStatus.Active)
        {
            return;
        }

        Status = CheckInTokenStatus.Revoked;
        SetUpdatedAudit(utcNow);
    }

    public void Expire(DateTimeOffset utcNow)
    {
        if (Status != CheckInTokenStatus.Active)
        {
            return;
        }

        Status = CheckInTokenStatus.Expired;
        SetUpdatedAudit(utcNow);
    }
}
