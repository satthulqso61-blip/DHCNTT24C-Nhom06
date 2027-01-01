using ClinicHub.Application.Common.Models;
using ClinicHub.Domain.Common;
using ClinicHub.Domain.Enums;

namespace ClinicHub.Application.Features.Scheduling;

public interface ISchedulingService
{
    // Doctor / Admin: Schedule slot management
    Task<Result<IReadOnlyList<ScheduleSlotDto>>> GetDoctorScheduleSlotsAsync(
        long actorUserId,
        bool isAdmin,
        long? doctorId,
        DateOnly? fromDate,
        DateOnly? toDate,
        CancellationToken cancellationToken = default);

    Task<Result<ScheduleSlotDto>> CreateScheduleSlotAsync(
        long actorUserId,
        bool isAdmin,
        CreateScheduleSlotRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<BatchCreateSlotsResultDto>> BatchCreateScheduleSlotsAsync(
        long actorUserId,
        bool isAdmin,
        BatchCreateScheduleSlotsRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<ScheduleSlotDto>> UpdateScheduleSlotAsync(
        long actorUserId,
        bool isAdmin,
        long slotId,
        UpdateScheduleSlotRequest request,
        CancellationToken cancellationToken = default);

    Task<Result> DeleteScheduleSlotAsync(
        long actorUserId,
        bool isAdmin,
        long slotId,
        CancellationToken cancellationToken = default);

    // Public / Patient / Admin: Available slots
    Task<Result<IReadOnlyList<ScheduleSlotDto>>> GetAvailableSlotsByDoctorAsync(
        long doctorId,
        DateOnly date,
        CancellationToken cancellationToken = default);

    // Patient: Book, view history, cancel
    Task<Result<AppointmentDto>> BookAppointmentAsync(
        long patientUserId,
        CreateAppointmentRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<PagedResult<AppointmentDto>>> GetMyAppointmentsAsync(
        long patientUserId,
        string? tab,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<Result<CancelAppointmentResultDto>> CancelMyAppointmentAsync(
        long patientUserId,
        long appointmentId,
        CancelAppointmentRequest request,
        CancellationToken cancellationToken = default);

    // Admin: Manage appointments, create on behalf of patient, update status
    Task<Result<PagedResult<AppointmentDto>>> GetAdminAppointmentsAsync(
        DateOnly? date,
        AppointmentStatus? status,
        long? doctorId,
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<Result<AppointmentDto>> AdminCreateAppointmentAsync(
        long adminUserId,
        AdminCreateAppointmentRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<AppointmentDto>> AdminUpdateAppointmentStatusAsync(
        long adminUserId,
        long appointmentId,
        AdminUpdateAppointmentStatusRequest request,
        CancellationToken cancellationToken = default);
}
