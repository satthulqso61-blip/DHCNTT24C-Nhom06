using ClinicHub.Domain.Entities;

namespace ClinicHub.Application.Common.Interfaces;

public sealed record GeneratedJwtResult(string AccessToken, DateTimeOffset ExpiresAtUtc);

public interface IJwtTokenService
{
    GeneratedJwtResult GenerateAccessToken(User user);
    string GenerateRawRefreshToken();
    string HashRefreshToken(string rawToken);
    DateTimeOffset GetRefreshTokenExpiry(DateTimeOffset utcNow);
}
