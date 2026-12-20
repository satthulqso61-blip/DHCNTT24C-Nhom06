using ClinicHub.Domain.Common;

namespace ClinicHub.Domain.Entities;

/// <summary>
/// Represents a clinical medical record associated with a single checked-in/completed appointment.
/// </summary>
public sealed class MedicalRecord : AuditableEntity
{
    private readonly List<Prescription> _prescriptions = [];

    private MedicalRecord()
    {
    }

    public long AppointmentId { get; private set; }
    public long PatientId { get; private set; }
    public long DoctorId { get; private set; }
    public string ChiefComplaint { get; private set; } = string.Empty;
    public string? ClinicalFindings { get; private set; }
    public string? DiagnosisCode { get; private set; }
    public string DiagnosisSummary { get; private set; } = string.Empty;
    public string TreatmentPlan { get; private set; } = string.Empty;
    public string? DoctorNotes { get; private set; }
    public DateOnly? FollowUpDate { get; private set; }
    public bool IsFinalized { get; private set; }
    public DateTimeOffset? FinalizedAt { get; private set; }

    public Appointment? Appointment { get; private set; }
    public User? Patient { get; private set; }
    public DoctorProfile? Doctor { get; private set; }
    public IReadOnlyCollection<Prescription> Prescriptions => _prescriptions.AsReadOnly();

    public static MedicalRecord Create(
        long appointmentId,
        long patientId,
        long doctorId,
        string chiefComplaint,
        string diagnosisSummary,
        string treatmentPlan,
        DateTimeOffset utcNow,
        string? clinicalFindings = null,
        string? diagnosisCode = null,
        string? doctorNotes = null,
        DateOnly? followUpDate = null)
    {
        if (appointmentId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(appointmentId), "AppointmentId must be positive.");
        }

        if (patientId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(patientId), "PatientId must be positive.");
        }

        if (doctorId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(doctorId), "DoctorId must be positive.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(chiefComplaint);
        ArgumentException.ThrowIfNullOrWhiteSpace(diagnosisSummary);
        ArgumentException.ThrowIfNullOrWhiteSpace(treatmentPlan);

        var record = new MedicalRecord
        {
            AppointmentId = appointmentId,
            PatientId = patientId,
            DoctorId = doctorId,
            ChiefComplaint = chiefComplaint.Trim(),
            ClinicalFindings = NormalizeOptional(clinicalFindings),
            DiagnosisCode = NormalizeOptional(diagnosisCode)?.ToUpperInvariant(),
            DiagnosisSummary = diagnosisSummary.Trim(),
            TreatmentPlan = treatmentPlan.Trim(),
            DoctorNotes = NormalizeOptional(doctorNotes),
            FollowUpDate = followUpDate,
            IsFinalized = false
        };

        record.SetCreatedAudit(utcNow);
        return record;
    }

    public void UpdateDraft(
        string chiefComplaint,
        string diagnosisSummary,
        string treatmentPlan,
        DateTimeOffset utcNow,
        string? clinicalFindings = null,
        string? diagnosisCode = null,
        string? doctorNotes = null,
        DateOnly? followUpDate = null)
    {
        EnsureEditable();
        ArgumentException.ThrowIfNullOrWhiteSpace(chiefComplaint);
        ArgumentException.ThrowIfNullOrWhiteSpace(diagnosisSummary);
        ArgumentException.ThrowIfNullOrWhiteSpace(treatmentPlan);

        ChiefComplaint = chiefComplaint.Trim();
        ClinicalFindings = NormalizeOptional(clinicalFindings);
        DiagnosisCode = NormalizeOptional(diagnosisCode)?.ToUpperInvariant();
        DiagnosisSummary = diagnosisSummary.Trim();
        TreatmentPlan = treatmentPlan.Trim();
        DoctorNotes = NormalizeOptional(doctorNotes);
        FollowUpDate = followUpDate;
        SetUpdatedAudit(utcNow);
    }

    public void ReplacePrescriptions(IEnumerable<Prescription> prescriptions, DateTimeOffset utcNow)
    {
        EnsureEditable();
        ArgumentNullException.ThrowIfNull(prescriptions);

        _prescriptions.Clear();
        foreach (Prescription prescription in prescriptions)
        {
            _prescriptions.Add(prescription);
        }

        SetUpdatedAudit(utcNow);
    }

    public void Finalize(DateTimeOffset utcNow)
    {
        EnsureEditable();

        IsFinalized = true;
        FinalizedAt = utcNow;
        SetUpdatedAudit(utcNow);
    }

    private void EnsureEditable()
    {
        if (IsFinalized)
        {
            throw new InvalidOperationException("Finalized medical records are immutable and cannot be modified.");
        }
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
