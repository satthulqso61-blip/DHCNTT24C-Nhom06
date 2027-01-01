using ClinicHub.Domain.Entities;
using ClinicHub.Domain.Enums;

namespace ClinicHub.Application.Common.Interfaces;

public interface IAppointmentRepository
{
    Task<Appointment?> GetByIdAsync(long id, CancellationToken cancellationToken = default);
    Task<Appointment?> GetByIdWithDetailsAsync(long id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Appointment>> GetDoctorAppointmentsByDateAsync(
        long doctorId,
        DateOnly date,
        CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<Appointment> Items, int TotalCount)> GetPatientAppointmentsAsync(
        long patientId,
        bool? upcomingOnly,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<Appointment> Items, int TotalCount)> GetAdminAppointmentsAsync(
        DateOnly? date,
        AppointmentStatus? status,
        long? doctorId,
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
    Task<bool> HasActiveAppointmentForSlotAsync(
        long scheduleSlotId,
        CancellationToken cancellationToken = default);
    Task AddAsync(Appointment appointment, CancellationToken cancellationToken = default);
}
