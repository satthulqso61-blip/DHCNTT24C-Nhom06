using FluentValidation;

namespace ClinicHub.Application.Features.Visits;

public sealed class QrCheckInRequestValidator : AbstractValidator<QrCheckInRequest>
{
    public QrCheckInRequestValidator()
    {
        RuleFor(x => x.QrPayload)
            .NotEmpty().WithMessage("QR payload is required.")
            .MaximumLength(256).WithMessage("QR payload must not exceed 256 characters.");
    }
}

public sealed class PrescriptionItemRequestValidator : AbstractValidator<PrescriptionItemRequest>
{
    public PrescriptionItemRequestValidator()
    {
        RuleFor(x => x.MedicationName)
            .NotEmpty().WithMessage("Medication name is required.")
            .MaximumLength(200);

        RuleFor(x => x.Dosage)
            .NotEmpty().WithMessage("Dosage is required.")
            .MaximumLength(100);

        RuleFor(x => x.Frequency)
            .NotEmpty().WithMessage("Frequency is required.")
            .MaximumLength(100);

        RuleFor(x => x.DurationDays)
            .InclusiveBetween(1, 365).WithMessage("DurationDays must be between 1 and 365.");

        RuleFor(x => x.Instructions)
            .MaximumLength(500)
            .When(x => !string.IsNullOrWhiteSpace(x.Instructions));
    }
}

public sealed class SaveMedicalRecordRequestValidator : AbstractValidator<SaveMedicalRecordRequest>
{
    public SaveMedicalRecordRequestValidator()
    {
        RuleFor(x => x.AppointmentId)
            .GreaterThan(0).WithMessage("AppointmentId must be greater than zero.");

        RuleFor(x => x.ChiefComplaint)
            .NotEmpty().WithMessage("Chief complaint is required.")
            .MaximumLength(500);

        RuleFor(x => x.ClinicalFindings)
            .MaximumLength(2000)
            .When(x => !string.IsNullOrWhiteSpace(x.ClinicalFindings));

        RuleFor(x => x.DiagnosisCode)
            .MaximumLength(32)
            .When(x => !string.IsNullOrWhiteSpace(x.DiagnosisCode));

        RuleFor(x => x.DiagnosisSummary)
            .NotEmpty().WithMessage("Diagnosis summary is required.")
            .MaximumLength(1000);

        RuleFor(x => x.TreatmentPlan)
            .NotEmpty().WithMessage("Treatment plan is required.")
            .MaximumLength(2000);

        RuleFor(x => x.DoctorNotes)
            .MaximumLength(2000)
            .When(x => !string.IsNullOrWhiteSpace(x.DoctorNotes));

        RuleForEach(x => x.Prescriptions)
            .SetValidator(new PrescriptionItemRequestValidator())
            .When(x => x.Prescriptions is not null);
    }
}

public sealed class UpdateMedicalRecordRequestValidator : AbstractValidator<UpdateMedicalRecordRequest>
{
    public UpdateMedicalRecordRequestValidator()
    {
        RuleFor(x => x.ChiefComplaint)
            .NotEmpty().WithMessage("Chief complaint is required.")
            .MaximumLength(500);

        RuleFor(x => x.ClinicalFindings)
            .MaximumLength(2000)
            .When(x => !string.IsNullOrWhiteSpace(x.ClinicalFindings));

        RuleFor(x => x.DiagnosisCode)
            .MaximumLength(32)
            .When(x => !string.IsNullOrWhiteSpace(x.DiagnosisCode));

        RuleFor(x => x.DiagnosisSummary)
            .NotEmpty().WithMessage("Diagnosis summary is required.")
            .MaximumLength(1000);

        RuleFor(x => x.TreatmentPlan)
            .NotEmpty().WithMessage("Treatment plan is required.")
            .MaximumLength(2000);

        RuleFor(x => x.DoctorNotes)
            .MaximumLength(2000)
            .When(x => !string.IsNullOrWhiteSpace(x.DoctorNotes));

        RuleForEach(x => x.Prescriptions)
            .SetValidator(new PrescriptionItemRequestValidator())
            .When(x => x.Prescriptions is not null);
    }
}

public sealed class ConfirmPaymentRequestValidator : AbstractValidator<ConfirmPaymentRequest>
{
    public ConfirmPaymentRequestValidator()
    {
        RuleFor(x => x.Note)
            .MaximumLength(500)
            .When(x => !string.IsNullOrWhiteSpace(x.Note));
    }
}
