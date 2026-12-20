using ClinicHub.Domain.Entities;

namespace ClinicHub.Application.Common.Interfaces;

public interface ICheckInTokenRepository
{
    Task<CheckInToken?> GetByTokenHashWithAppointmentAsync(string tokenHash, CancellationToken cancellationToken = default);
    Task<CheckInToken?> GetActiveByAppointmentIdAsync(long appointmentId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CheckInToken>> GetActiveTokensByAppointmentIdAsync(long appointmentId, CancellationToken cancellationToken = default);
    Task AddAsync(CheckInToken token, CancellationToken cancellationToken = default);
}
