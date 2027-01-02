using ClinicHub.Domain.Enums;

namespace ClinicHub.Application.Features.Scheduling;

public sealed record CreateScheduleSlotRequest(
    DateOnly WorkDate,
    DateTimeOffset StartTimeUtc,
    DateTimeOffset EndTimeUtc,
    long? DoctorId = null);

public sealed record BatchCreateScheduleSlotsRequest(
    DateOnly WorkDate,
    string StartTimeLocal,
    string EndTimeLocal,
    int SlotDurationMinutes = 30,
    long? DoctorId = null);

public sealed record UpdateScheduleSlotRequest(
    DateTimeOffset? StartTimeUtc = null,
    DateTimeOffset? EndTimeUtc = null,
    bool? IsLocked = null);

public sealed record CreateAppointmentRequest(
    long ScheduleSlotId,
    long? MedicalServiceId = null,
    string? SymptomsNote = null);

public sealed record AdminCreateAppointmentRequest(
    long PatientId,
    long ScheduleSlotId,
    long? MedicalServiceId = null,
    string? SymptomsNote = null);

public sealed record CancelAppointmentRequest(
    string? Reason = null);

public sealed record AdminUpdateAppointmentStatusRequest(
    AppointmentStatus Status,
    string? Reason = null);
