using ClinicHub.Domain.Entities;
using ClinicHub.Domain.Enums;

namespace ClinicHub.Application.Features.Visits;

public sealed record QrTicketDto(
    long AppointmentId,
    string AppointmentCode,
    DateOnly AppointmentDate,
    string QrPayload,
    CheckInTokenStatus Status,
    DateTimeOffset ValidFromUtc,
    DateTimeOffset ExpiresAtUtc);

public sealed record QrVerificationDto(
    long AppointmentId,
    string AppointmentCode,
    DateOnly AppointmentDate,
    DateTimeOffset StartTimeUtc,
    DateTimeOffset EndTimeUtc,
    long PatientId,
    string PatientFullName,
    long DoctorId,
    string DoctorFullName,
    string? ServiceName,
    AppointmentStatus AppointmentStatus,
    PaymentStatus PaymentStatus,
    CheckInTokenStatus TokenStatus);

public sealed record CheckInResultDto(
    long AppointmentId,
    string AppointmentCode,
    string PatientFullName,
    string DoctorFullName,
    DateOnly AppointmentDate,
    DateTimeOffset CheckedInAtUtc,
    AppointmentStatus Status,
    PaymentStatus PaymentStatus);

public sealed record DoctorAppointmentItemDto(
    long AppointmentId,
    string AppointmentCode,
    DateOnly AppointmentDate,
    DateTimeOffset StartTimeUtc,
    DateTimeOffset EndTimeUtc,
    long PatientId,
    string PatientFullName,
    string? PatientPhone,
    string? ServiceName,
    string? SymptomsNote,
    AppointmentStatus Status,
    PaymentStatus PaymentStatus,
    DateTimeOffset? CheckedInAtUtc,
    DateTimeOffset? CompletedAtUtc,
    long? MedicalRecordId,
    bool IsMedicalRecordFinalized);

public sealed record PrescriptionDto(
    long Id,
    string MedicationName,
    string Dosage,
    string Frequency,
    int DurationDays,
    string? Instructions);

public sealed record MedicalRecordDto(
    long Id,
    long AppointmentId,
    string AppointmentCode,
    DateOnly AppointmentDate,
    long PatientId,
    string PatientFullName,
    long DoctorId,
    string DoctorFullName,
    string ChiefComplaint,
    string? ClinicalFindings,
    string? DiagnosisCode,
    string DiagnosisSummary,
    string TreatmentPlan,
    string? DoctorNotes,
    DateOnly? FollowUpDate,
    bool IsFinalized,
    DateTimeOffset? FinalizedAtUtc,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? UpdatedAtUtc,
    IReadOnlyList<PrescriptionDto> Prescriptions);

public sealed record MedicalRecordSummaryDto(
    long Id,
    long AppointmentId,
    string AppointmentCode,
    DateOnly AppointmentDate,
    long DoctorId,
    string DoctorFullName,
    string? DiagnosisCode,
    string DiagnosisSummary,
    bool IsFinalized,
    DateTimeOffset? FinalizedAtUtc);

public sealed record PaymentConfirmationDto(
    long AppointmentId,
    string AppointmentCode,
    PaymentStatus PaymentStatus,
    DateTimeOffset PaidAtUtc,
    long PaidConfirmedByUserId,
    string? PaymentNote);

internal static class VisitMappings
{
    public static DoctorAppointmentItemDto ToDoctorAppointmentItemDto(this Appointment appointment) =>
        new(
            appointment.Id,
            appointment.AppointmentCode,
            appointment.AppointmentDate,
            appointment.StartTimeUtc,
            appointment.EndTimeUtc,
            appointment.PatientId,
            appointment.Patient?.FullName ?? string.Empty,
            appointment.Patient?.Phone,
            appointment.MedicalService?.Name,
            appointment.SymptomsNote,
            appointment.Status,
            appointment.PaymentStatus,
            appointment.CheckedInAt,
            appointment.CompletedAt,
            appointment.MedicalRecord?.Id,
            appointment.MedicalRecord?.IsFinalized ?? false);

    public static MedicalRecordDto ToDto(this MedicalRecord record) =>
        new(
            record.Id,
            record.AppointmentId,
            record.Appointment?.AppointmentCode ?? string.Empty,
            record.Appointment?.AppointmentDate ?? default,
            record.PatientId,
            record.Patient?.FullName ?? record.Appointment?.Patient?.FullName ?? string.Empty,
            record.DoctorId,
            record.Doctor?.User?.FullName ?? record.Appointment?.Doctor?.User?.FullName ?? string.Empty,
            record.ChiefComplaint,
            record.ClinicalFindings,
            record.DiagnosisCode,
            record.DiagnosisSummary,
            record.TreatmentPlan,
            record.DoctorNotes,
            record.FollowUpDate,
            record.IsFinalized,
            record.FinalizedAt,
            record.CreatedAt,
            record.UpdatedAt,
            record.Prescriptions
                .OrderBy(p => p.Id)
                .Select(p => new PrescriptionDto(
                    p.Id,
                    p.MedicationName,
                    p.Dosage,
                    p.Frequency,
                    p.DurationDays,
                    p.Instructions))
                .ToList());

    public static MedicalRecordSummaryDto ToSummaryDto(this MedicalRecord record) =>
        new(
            record.Id,
            record.AppointmentId,
            record.Appointment?.AppointmentCode ?? string.Empty,
            record.Appointment?.AppointmentDate ?? default,
            record.DoctorId,
            record.Doctor?.User?.FullName ?? record.Appointment?.Doctor?.User?.FullName ?? string.Empty,
            record.DiagnosisCode,
            record.DiagnosisSummary,
            record.IsFinalized,
            record.FinalizedAt);
}
