using ClinicHub.Application.Common.Interfaces;
using ClinicHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ClinicHub.Infrastructure.Persistence.Repositories;

public sealed class RefreshTokenRepository : IRefreshTokenRepository
{
    private readonly ClinicHubDbContext _dbContext;

    public RefreshTokenRepository(ClinicHubDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<RefreshToken?> GetByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default) =>
        _dbContext.RefreshTokens.FirstOrDefaultAsync(x => x.TokenHash == tokenHash, cancellationToken);

    public Task AddAsync(RefreshToken token, CancellationToken cancellationToken = default) =>
        _dbContext.RefreshTokens.AddAsync(token, cancellationToken).AsTask();

    public async Task RevokeFamilyAsync(
        Guid tokenFamilyId,
        DateTimeOffset utcNow,
        CancellationToken cancellationToken = default)
    {
        List<RefreshToken> tokens = await _dbContext.RefreshTokens
            .Where(x => x.TokenFamilyId == tokenFamilyId && x.RevokedAt == null)
            .ToListAsync(cancellationToken);

        foreach (RefreshToken token in tokens)
        {
            token.Revoke(utcNow);
        }
    }

    public async Task RevokeAllForUserAsync(
        long userId,
        DateTimeOffset utcNow,
        CancellationToken cancellationToken = default)
    {
        List<RefreshToken> tokens = await _dbContext.RefreshTokens
            .Where(x => x.UserId == userId && x.RevokedAt == null)
            .ToListAsync(cancellationToken);

        foreach (RefreshToken token in tokens)
        {
            token.Revoke(utcNow);
        }
    }
}
