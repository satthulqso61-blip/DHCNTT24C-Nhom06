using ClinicHub.Domain.Common;

namespace ClinicHub.Domain.Entities;

/// <summary>
/// Represents a prescription item belonging to a medical record.
/// </summary>
public sealed class Prescription : AuditableEntity
{
    private Prescription()
    {
    }

    public long MedicalRecordId { get; private set; }
    public string MedicationName { get; private set; } = string.Empty;
    public string Dosage { get; private set; } = string.Empty;
    public string Frequency { get; private set; } = string.Empty;
    public int DurationDays { get; private set; }
    public string? Instructions { get; private set; }

    public MedicalRecord? MedicalRecord { get; private set; }

    public static Prescription Create(
        long medicalRecordId,
        string medicationName,
        string dosage,
        string frequency,
        int durationDays,
        DateTimeOffset utcNow,
        string? instructions = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(medicationName);
        ArgumentException.ThrowIfNullOrWhiteSpace(dosage);
        ArgumentException.ThrowIfNullOrWhiteSpace(frequency);

        if (durationDays <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(durationDays), "DurationDays must be greater than zero.");
        }

        var prescription = new Prescription
        {
            MedicalRecordId = medicalRecordId,
            MedicationName = medicationName.Trim(),
            Dosage = dosage.Trim(),
            Frequency = frequency.Trim(),
            DurationDays = durationDays,
            Instructions = string.IsNullOrWhiteSpace(instructions) ? null : instructions.Trim()
        };

        prescription.SetCreatedAudit(utcNow);
        return prescription;
    }
}
