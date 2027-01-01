using ClinicHub.Domain.Enums;

namespace ClinicHub.Application.Features.Scheduling;

public sealed record ScheduleSlotDto(
    long Id,
    long DoctorId,
    string DoctorFullName,
    DateOnly WorkDate,
    DateTimeOffset StartTimeUtc,
    DateTimeOffset EndTimeUtc,
    ScheduleSlotStatus Status);

public sealed record AppointmentDto(
    long Id,
    string AppointmentCode,
    long PatientId,
    string PatientFullName,
    string? PatientPhone,
    long DoctorId,
    string DoctorFullName,
    string? DoctorSpecialtyName,
    long? ScheduleSlotId,
    long? MedicalServiceId,
    string? ServiceName,
    DateOnly AppointmentDate,
    DateTimeOffset StartTimeUtc,
    DateTimeOffset EndTimeUtc,
    AppointmentStatus Status,
    PaymentStatus PaymentStatus,
    DateTimeOffset? PaidAtUtc,
    string? SymptomsNote,
    DateTimeOffset? CheckedInAtUtc,
    DateTimeOffset? CompletedAtUtc,
    DateTimeOffset? CancelledAtUtc,
    string? CancelReason,
    long? MedicalRecordId,
    bool IsMedicalRecordFinalized,
    bool IsLateCancelWindow,
    DateTimeOffset CreatedAtUtc);

public sealed record CancelAppointmentResultDto(
    long AppointmentId,
    string AppointmentCode,
    AppointmentStatus Status,
    bool IsLateCancel,
    int LateCancelCount,
    DateTimeOffset? BookingLockedUntilUtc);

public sealed record BatchCreateSlotsResultDto(
    int CreatedCount,
    int SkippedOverlapCount,
    IReadOnlyList<ScheduleSlotDto> CreatedSlots);
