using ClinicHub.Application.Common.Interfaces;
using ClinicHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ClinicHub.Infrastructure.Persistence.Repositories;

public sealed class MedicalRecordRepository : IMedicalRecordRepository
{
    private readonly ClinicHubDbContext _dbContext;

    public MedicalRecordRepository(ClinicHubDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<MedicalRecord?> GetByIdWithDetailsAsync(long id, CancellationToken cancellationToken = default) =>
        _dbContext.MedicalRecords
            .Include(x => x.Appointment)
            .Include(x => x.Patient)
            .Include(x => x.Doctor!)
                .ThenInclude(d => d.User)
            .Include(x => x.Prescriptions)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<MedicalRecord?> GetByAppointmentIdWithDetailsAsync(
        long appointmentId,
        CancellationToken cancellationToken = default) =>
        _dbContext.MedicalRecords
            .Include(x => x.Appointment)
            .Include(x => x.Patient)
            .Include(x => x.Doctor!)
                .ThenInclude(d => d.User)
            .Include(x => x.Prescriptions)
            .FirstOrDefaultAsync(x => x.AppointmentId == appointmentId, cancellationToken);

    public async Task<(IReadOnlyList<MedicalRecord> Items, int TotalCount)> GetFinalizedByPatientPagedAsync(
        long patientId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        IQueryable<MedicalRecord> query = _dbContext.MedicalRecords
            .AsNoTracking()
            .Include(x => x.Appointment)
            .Include(x => x.Doctor!)
                .ThenInclude(d => d.User)
            .Where(x => x.PatientId == patientId && x.IsFinalized);

        int totalCount = await query.CountAsync(cancellationToken);

        List<MedicalRecord> items = await query
            .OrderByDescending(x => x.FinalizedAt)
            .ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public Task AddAsync(MedicalRecord record, CancellationToken cancellationToken = default) =>
        _dbContext.MedicalRecords.AddAsync(record, cancellationToken).AsTask();
}
