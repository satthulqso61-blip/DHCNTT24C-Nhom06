using ClinicHub.Domain.Entities;

namespace ClinicHub.Application.Common.Interfaces;

public interface IRefreshTokenRepository
{
    Task<RefreshToken?> GetByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default);
    Task AddAsync(RefreshToken token, CancellationToken cancellationToken = default);
    Task RevokeFamilyAsync(Guid tokenFamilyId, DateTimeOffset utcNow, CancellationToken cancellationToken = default);
    Task RevokeAllForUserAsync(long userId, DateTimeOffset utcNow, CancellationToken cancellationToken = default);
}
