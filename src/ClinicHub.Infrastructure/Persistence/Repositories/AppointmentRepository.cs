using ClinicHub.Application.Common.Interfaces;
using ClinicHub.Domain.Entities;
using ClinicHub.Domain.Enums;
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

    public async Task<(IReadOnlyList<Appointment> Items, int TotalCount)> GetPatientAppointmentsAsync(
        long patientId,
        bool? upcomingOnly,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Appointment> query = _dbContext.Appointments
            .AsNoTracking()
            .Include(x => x.Patient)
            .Include(x => x.Doctor!)
                .ThenInclude(d => d.User)
            .Include(x => x.MedicalService)
            .Include(x => x.MedicalRecord)
            .Where(x => x.PatientId == patientId);

        if (upcomingOnly == true)
        {
            query = query.Where(x => x.Status == AppointmentStatus.Confirmed || x.Status == AppointmentStatus.CheckedIn);
        }
        else if (upcomingOnly == false)
        {
            query = query.Where(x =>
                x.Status == AppointmentStatus.Completed ||
                x.Status == AppointmentStatus.Cancelled ||
                x.Status == AppointmentStatus.NoShow);
        }

        int totalCount = await query.CountAsync(cancellationToken);

        IQueryable<Appointment> ordered = upcomingOnly == true
            ? query.OrderBy(x => x.StartTimeUtc)
            : query.OrderByDescending(x => x.StartTimeUtc);

        List<Appointment> items = await ordered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<(IReadOnlyList<Appointment> Items, int TotalCount)> GetAdminAppointmentsAsync(
        DateOnly? date,
        AppointmentStatus? status,
        long? doctorId,
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Appointment> query = _dbContext.Appointments
            .AsNoTracking()
            .Include(x => x.Patient)
            .Include(x => x.Doctor!)
                .ThenInclude(d => d.User)
            .Include(x => x.MedicalService)
            .Include(x => x.MedicalRecord);

        if (date.HasValue)
        {
            query = query.Where(x => x.AppointmentDate == date.Value);
        }

        if (status.HasValue)
        {
            query = query.Where(x => x.Status == status.Value);
        }

        if (doctorId.HasValue)
        {
            query = query.Where(x => x.DoctorId == doctorId.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            string pattern = search.Trim().ToLowerInvariant();
            query = query.Where(x =>
                x.AppointmentCode.ToLower().Contains(pattern) ||
                (x.Patient != null && (x.Patient.FullName.ToLower().Contains(pattern) ||
                                       (x.Patient.Phone != null && x.Patient.Phone.ToLower().Contains(pattern)))) ||
                (x.Doctor != null && x.Doctor.User != null && x.Doctor.User.FullName.ToLower().Contains(pattern)));
        }

        int totalCount = await query.CountAsync(cancellationToken);
        List<Appointment> items = await query
            .OrderByDescending(x => x.AppointmentDate)
            .ThenBy(x => x.StartTimeUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public Task<bool> HasActiveAppointmentForSlotAsync(
        long scheduleSlotId,
        CancellationToken cancellationToken = default) =>
        _dbContext.Appointments.AnyAsync(
            x => x.ScheduleSlotId == scheduleSlotId &&
                 (x.Status == AppointmentStatus.Confirmed || x.Status == AppointmentStatus.CheckedIn),
            cancellationToken);

    public Task AddAsync(Appointment appointment, CancellationToken cancellationToken = default) =>
        _dbContext.Appointments.AddAsync(appointment, cancellationToken).AsTask();
}
