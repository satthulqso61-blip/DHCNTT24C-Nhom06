using ClinicHub.Application.Common.Interfaces;
using ClinicHub.Domain.Entities;
using ClinicHub.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace ClinicHub.Infrastructure.Persistence.Repositories;

public sealed class CheckInTokenRepository : ICheckInTokenRepository
{
    private readonly ClinicHubDbContext _dbContext;

    public CheckInTokenRepository(ClinicHubDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<CheckInToken?> GetByTokenHashWithAppointmentAsync(
        string tokenHash,
        CancellationToken cancellationToken = default) =>
        _dbContext.CheckInTokens
            .Include(x => x.Appointment!)
                .ThenInclude(a => a.Patient)
            .Include(x => x.Appointment!)
                .ThenInclude(a => a.Doctor!)
                    .ThenInclude(d => d.User)
            .Include(x => x.Appointment!)
                .ThenInclude(a => a.MedicalService)
            .FirstOrDefaultAsync(x => x.TokenHash == tokenHash, cancellationToken);

    public Task<CheckInToken?> GetActiveByAppointmentIdAsync(
        long appointmentId,
        CancellationToken cancellationToken = default) =>
        _dbContext.CheckInTokens
            .FirstOrDefaultAsync(
                x => x.AppointmentId == appointmentId && x.Status == CheckInTokenStatus.Active,
                cancellationToken);

    public async Task<IReadOnlyList<CheckInToken>> GetActiveTokensByAppointmentIdAsync(
        long appointmentId,
        CancellationToken cancellationToken = default) =>
        await _dbContext.CheckInTokens
            .Where(x => x.AppointmentId == appointmentId && x.Status == CheckInTokenStatus.Active)
            .ToListAsync(cancellationToken);

    public Task AddAsync(CheckInToken token, CancellationToken cancellationToken = default) =>
        _dbContext.CheckInTokens.AddAsync(token, cancellationToken).AsTask();
}
