using ClinicHub.Application.Common.Interfaces;
using ClinicHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ClinicHub.Infrastructure.Persistence.Repositories;

public sealed class DoctorProfileRepository : IDoctorProfileRepository
{
    private readonly ClinicHubDbContext _dbContext;

    public DoctorProfileRepository(ClinicHubDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<DoctorProfile?> GetByUserIdAsync(long userId, CancellationToken cancellationToken = default) =>
        _dbContext.DoctorProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.UserId == userId, cancellationToken);

    public Task AddAsync(DoctorProfile profile, CancellationToken cancellationToken = default) =>
        _dbContext.DoctorProfiles.AddAsync(profile, cancellationToken).AsTask();
}
