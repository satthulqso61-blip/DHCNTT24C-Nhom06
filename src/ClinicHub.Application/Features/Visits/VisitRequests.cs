namespace ClinicHub.Application.Features.Visits;

public sealed record QrCheckInRequest(string QrPayload);

public sealed record PrescriptionItemRequest(
    string MedicationName,
    string Dosage,
    string Frequency,
    int DurationDays,
    string? Instructions = null);

public sealed record SaveMedicalRecordRequest(
    long AppointmentId,
    string ChiefComplaint,
    string? ClinicalFindings,
    string? DiagnosisCode,
    string DiagnosisSummary,
    string TreatmentPlan,
    string? DoctorNotes,
    DateOnly? FollowUpDate,
    IReadOnlyList<PrescriptionItemRequest>? Prescriptions = null,
    bool FinalizeNow = false);

public sealed record UpdateMedicalRecordRequest(
    string ChiefComplaint,
    string? ClinicalFindings,
    string? DiagnosisCode,
    string DiagnosisSummary,
    string TreatmentPlan,
    string? DoctorNotes,
    DateOnly? FollowUpDate,
    IReadOnlyList<PrescriptionItemRequest>? Prescriptions = null);

public sealed record ConfirmPaymentRequest(string? Note = null);
