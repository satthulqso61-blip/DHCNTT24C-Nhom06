using ClinicHub.Application.Common.Interfaces;
using ClinicHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ClinicHub.Infrastructure.Persistence.Repositories;

public sealed class AppointmentRepository : IAppointmentRepository
{
    private readonly ClinicHubDbContext _dbContext;

    public AppointmentRepository(ClinicHubDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Appointment?> GetByIdAsync(long id, CancellationToken cancellationToken = default) =>
        _dbContext.Appointments.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<Appointment?> GetByIdWithDetailsAsync(long id, CancellationToken cancellationToken = default) =>
        _dbContext.Appointments
            .Include(x => x.Patient)
            .Include(x => x.Doctor!)
                .ThenInclude(d => d.User)
            .Include(x => x.MedicalService)
            .Include(x => x.MedicalRecord)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Appointment>> GetDoctorAppointmentsByDateAsync(
        long doctorId,
        DateOnly date,
        CancellationToken cancellationToken = default) =>
        await _dbContext.Appointments
            .AsNoTracking()
            .Include(x => x.Patient)
            .Include(x => x.MedicalService)
            .Include(x => x.MedicalRecord)
            .Where(x => x.DoctorId == doctorId && x.AppointmentDate == date)
            .OrderBy(x => x.StartTimeUtc)
            .ToListAsync(cancellationToken);

    public Task AddAsync(Appointment appointment, CancellationToken cancellationToken = default) =>
        _dbContext.Appointments.AddAsync(appointment, cancellationToken).AsTask();
}
