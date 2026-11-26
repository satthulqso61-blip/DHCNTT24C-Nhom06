using ClinicHub.Domain.Common;

namespace ClinicHub.Domain.Entities;

/// <summary>
/// Represents a hashed refresh token supporting rotation and reuse-detection revocation.
/// </summary>
public sealed class RefreshToken : AuditableEntity
{
    private RefreshToken()
    {
    }

    public long UserId { get; private set; }
    public string TokenHash { get; private set; } = string.Empty;
    public Guid TokenFamilyId { get; private set; }
    public DateTimeOffset ExpiresAt { get; private set; }
    public DateTimeOffset? RevokedAt { get; private set; }
    public string? ReplacedByTokenHash { get; private set; }

    public User? User { get; private set; }

    public static RefreshToken Create(
        long userId,
        string tokenHash,
        Guid tokenFamilyId,
        DateTimeOffset expiresAt,
        DateTimeOffset utcNow)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tokenHash);

        var token = new RefreshToken
        {
            UserId = userId,
            TokenHash = tokenHash,
            TokenFamilyId = tokenFamilyId,
            ExpiresAt = expiresAt
        };

        token.SetCreatedAudit(utcNow);
        return token;
    }

    public bool IsRevoked => RevokedAt.HasValue;
    public bool IsExpired(DateTimeOffset utcNow) => ExpiresAt <= utcNow;
    public bool IsActive(DateTimeOffset utcNow) => !IsRevoked && !IsExpired(utcNow);

    public void Revoke(DateTimeOffset utcNow, string? replacedByTokenHash = null)
    {
        if (RevokedAt.HasValue)
        {
            return;
        }

        RevokedAt = utcNow;
        ReplacedByTokenHash = replacedByTokenHash;
        SetUpdatedAudit(utcNow);
    }
}
