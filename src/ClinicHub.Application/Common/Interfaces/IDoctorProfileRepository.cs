using ClinicHub.Domain.Entities;

namespace ClinicHub.Application.Common.Interfaces;

public interface IDoctorProfileRepository
{
    Task<DoctorProfile?> GetByUserIdAsync(long userId, CancellationToken cancellationToken = default);
    Task AddAsync(DoctorProfile profile, CancellationToken cancellationToken = default);
}
