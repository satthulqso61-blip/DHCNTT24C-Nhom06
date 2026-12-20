using ClinicHub.Application.Common.Interfaces;
using ClinicHub.Application.Common.Models;
using ClinicHub.Application.Common.Validation;
using ClinicHub.Domain.Common;
using ClinicHub.Domain.Entities;
using ClinicHub.Domain.Enums;
using FluentValidation;
using Microsoft.Extensions.Logging;

namespace ClinicHub.Application.Features.Visits;

public sealed class VisitService : IVisitService
{
    private const int MaxPageSize = 100;

    private readonly IAppointmentRepository _appointmentRepository;
    private readonly ICheckInTokenRepository _checkInTokenRepository;
    private readonly IMedicalRecordRepository _medicalRecordRepository;
    private readonly IDoctorProfileRepository _doctorProfileRepository;
    private readonly IQrTokenService _qrTokenService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;
    private readonly IValidator<QrCheckInRequest> _qrCheckInValidator;
    private readonly IValidator<SaveMedicalRecordRequest> _saveMedicalRecordValidator;
    private readonly IValidator<UpdateMedicalRecordRequest> _updateMedicalRecordValidator;
    private readonly IValidator<ConfirmPaymentRequest> _confirmPaymentValidator;
    private readonly ILogger<VisitService> _logger;

    public VisitService(
        IAppointmentRepository appointmentRepository,
        ICheckInTokenRepository checkInTokenRepository,
        IMedicalRecordRepository medicalRecordRepository,
        IDoctorProfileRepository doctorProfileRepository,
        IQrTokenService qrTokenService,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider,
        IValidator<QrCheckInRequest> qrCheckInValidator,
        IValidator<SaveMedicalRecordRequest> saveMedicalRecordValidator,
        IValidator<UpdateMedicalRecordRequest> updateMedicalRecordValidator,
        IValidator<ConfirmPaymentRequest> confirmPaymentValidator,
        ILogger<VisitService> logger)
    {
        _appointmentRepository = appointmentRepository;
        _checkInTokenRepository = checkInTokenRepository;
        _medicalRecordRepository = medicalRecordRepository;
        _doctorProfileRepository = doctorProfileRepository;
        _qrTokenService = qrTokenService;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
        _qrCheckInValidator = qrCheckInValidator;
        _saveMedicalRecordValidator = saveMedicalRecordValidator;
        _updateMedicalRecordValidator = updateMedicalRecordValidator;
        _confirmPaymentValidator = confirmPaymentValidator;
        _logger = logger;
    }

    public async Task<Result<QrTicketDto>> IssueQrTicketAsync(
        long patientUserId,
        long appointmentId,
        CancellationToken cancellationToken = default)
    {
        Appointment? appointment = await _appointmentRepository.GetByIdWithDetailsAsync(appointmentId, cancellationToken);
        if (appointment is null)
        {
            return Error.NotFound("appointment.not_found", "Appointment was not found.");
        }

        if (appointment.PatientId != patientUserId)
        {
            return Error.Forbidden("auth.forbidden", "You do not have permission to access this appointment.");
        }

        if (appointment.Status != AppointmentStatus.Confirmed)
        {
            return Error.Conflict(
                "appointment.invalid_status_for_qr",
                $"QR ticket can only be issued for confirmed appointments (current status: {appointment.Status}).");
        }

        DateTimeOffset utcNow = _timeProvider.GetUtcNow();
        (DateTimeOffset validFromUtc, DateTimeOffset expiresAtUtc) = _qrTokenService.GetDayWindowUtc(appointment.AppointmentDate);

        if (expiresAtUtc <= utcNow)
        {
            return Error.Conflict(
                "appointment.date_passed",
                "Cannot issue a QR ticket for an appointment whose date has already passed.");
        }

        string qrPayload = _qrTokenService.GeneratePayload();
        string? tokenHash = _qrTokenService.HashPayload(qrPayload);
        if (tokenHash is null)
        {
            return Error.Failure("qr.generation_failed", "Failed to generate QR token hash.");
        }

        var token = CheckInToken.Create(
            appointment.Id,
            tokenHash,
            validFromUtc,
            expiresAtUtc,
            utcNow);

        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            IReadOnlyList<CheckInToken> existingActive =
                await _checkInTokenRepository.GetActiveTokensByAppointmentIdAsync(appointment.Id, ct);

            foreach (CheckInToken oldToken in existingActive)
            {
                oldToken.Revoke(utcNow);
            }

            await _checkInTokenRepository.AddAsync(token, ct);
            await _unitOfWork.SaveChangesAsync(ct);
        }, cancellationToken);

        _logger.LogInformation(
            "Issued QR check-in token for appointment {AppointmentId} owned by patient {PatientUserId}.",
            appointment.Id,
            patientUserId);

        return new QrTicketDto(
            appointment.Id,
            appointment.AppointmentCode,
            appointment.AppointmentDate,
            qrPayload,
            token.Status,
            token.ValidFrom,
            token.ExpiresAt);
    }

    public async Task<Result<QrVerificationDto>> VerifyQrCheckInAsync(
        long actorUserId,
        bool isAdmin,
        QrCheckInRequest request,
        CancellationToken cancellationToken = default)
    {
        Result<(CheckInToken Token, Appointment Appointment)> checkResult =
            await ResolveAndValidateCheckInAsync(actorUserId, isAdmin, request, cancellationToken);

        if (checkResult.IsFailure)
        {
            return checkResult.Error;
        }

        (CheckInToken token, Appointment appointment) = checkResult.Value;

        return new QrVerificationDto(
            appointment.Id,
            appointment.AppointmentCode,
            appointment.AppointmentDate,
            appointment.StartTimeUtc,
            appointment.EndTimeUtc,
            appointment.PatientId,
            appointment.Patient?.FullName ?? string.Empty,
            appointment.DoctorId,
            appointment.Doctor?.User?.FullName ?? string.Empty,
            appointment.MedicalService?.Name,
            appointment.Status,
            appointment.PaymentStatus,
            token.Status);
    }

    public async Task<Result<CheckInResultDto>> ConfirmQrCheckInAsync(
        long actorUserId,
        bool isAdmin,
        QrCheckInRequest request,
        CancellationToken cancellationToken = default)
    {
        Result<(CheckInToken Token, Appointment Appointment)> checkResult =
            await ResolveAndValidateCheckInAsync(actorUserId, isAdmin, request, cancellationToken);

        if (checkResult.IsFailure)
        {
            return checkResult.Error;
        }

        (CheckInToken token, Appointment appointment) = checkResult.Value;
        DateTimeOffset utcNow = _timeProvider.GetUtcNow();

        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            token.MarkUsed(actorUserId, utcNow);
            appointment.CheckIn(utcNow);
            await _unitOfWork.SaveChangesAsync(ct);
        }, cancellationToken);

        _logger.LogInformation(
            "Actor {ActorUserId} checked in appointment {AppointmentId} via QR token {CheckInTokenId}.",
            actorUserId,
            appointment.Id,
            token.Id);

        return new CheckInResultDto(
            appointment.Id,
            appointment.AppointmentCode,
            appointment.Patient?.FullName ?? string.Empty,
            appointment.Doctor?.User?.FullName ?? string.Empty,
            appointment.AppointmentDate,
            appointment.CheckedInAt ?? utcNow,
            appointment.Status,
            appointment.PaymentStatus);
    }

    public async Task<Result<IReadOnlyList<DoctorAppointmentItemDto>>> GetDoctorAppointmentsByDateAsync(
        long doctorUserId,
        DateOnly? date,
        CancellationToken cancellationToken = default)
    {
        DoctorProfile? doctorProfile = await _doctorProfileRepository.GetByUserIdAsync(doctorUserId, cancellationToken);
        if (doctorProfile is null)
        {
            return Error.NotFound("doctor_profile.not_found", "Doctor profile was not found.");
        }

        DateOnly targetDate = date ?? _qrTokenService.GetClinicDate(_timeProvider.GetUtcNow());
        IReadOnlyList<Appointment> appointments =
            await _appointmentRepository.GetDoctorAppointmentsByDateAsync(doctorProfile.Id, targetDate, cancellationToken);

        IReadOnlyList<DoctorAppointmentItemDto> items = appointments
            .OrderBy(a => a.StartTimeUtc)
            .Select(a => a.ToDoctorAppointmentItemDto())
            .ToList();

        return Result.Success(items);
    }

    public async Task<Result<MedicalRecordDto>> SaveMedicalRecordAsync(
        long doctorUserId,
        SaveMedicalRecordRequest request,
        CancellationToken cancellationToken = default)
    {
        Error? validationError = await ValidationHelper.ValidateAsync(_saveMedicalRecordValidator, request, cancellationToken);
        if (validationError is not null)
        {
            return validationError;
        }

        DoctorProfile? doctorProfile = await _doctorProfileRepository.GetByUserIdAsync(doctorUserId, cancellationToken);
        if (doctorProfile is null)
        {
            return Error.NotFound("doctor_profile.not_found", "Doctor profile was not found.");
        }

        Appointment? appointment = await _appointmentRepository.GetByIdWithDetailsAsync(request.AppointmentId, cancellationToken);
        if (appointment is null)
        {
            return Error.NotFound("appointment.not_found", "Appointment was not found.");
        }

        if (appointment.DoctorId != doctorProfile.Id)
        {
            return Error.Forbidden("auth.forbidden", "You can only record medical notes for your own appointments.");
        }

        DateTimeOffset utcNow = _timeProvider.GetUtcNow();
        MedicalRecord? existing = await _medicalRecordRepository.GetByAppointmentIdWithDetailsAsync(appointment.Id, cancellationToken);

        if (existing is not null)
        {
            if (existing.IsFinalized)
            {
                return Error.Conflict(
                    "medical_record.already_finalized",
                    "This medical record has already been finalized and cannot be modified.");
            }

            existing.UpdateDraft(
                request.ChiefComplaint,
                request.DiagnosisSummary,
                request.TreatmentPlan,
                utcNow,
                request.ClinicalFindings,
                request.DiagnosisCode,
                request.DoctorNotes,
                request.FollowUpDate);

            existing.ReplacePrescriptions(
                BuildPrescriptions(existing.Id, request.Prescriptions, utcNow),
                utcNow);

            await _unitOfWork.ExecuteInTransactionAsync(async ct =>
            {
                if (request.FinalizeNow)
                {
                    existing.Finalize(utcNow);
                    if (appointment.Status == AppointmentStatus.CheckedIn)
                    {
                        appointment.Complete(utcNow);
                    }
                }

                await _unitOfWork.SaveChangesAsync(ct);
            }, cancellationToken);

            return existing.ToDto();
        }

        if (appointment.Status is not (AppointmentStatus.CheckedIn or AppointmentStatus.Completed))
        {
            return Error.Conflict(
                "appointment.not_checked_in",
                $"Medical record can only be created after patient check-in (current status: {appointment.Status}).");
        }

        MedicalRecord record = MedicalRecord.Create(
            appointment.Id,
            appointment.PatientId,
            doctorProfile.Id,
            request.ChiefComplaint,
            request.DiagnosisSummary,
            request.TreatmentPlan,
            utcNow,
            request.ClinicalFindings,
            request.DiagnosisCode,
            request.DoctorNotes,
            request.FollowUpDate);

        if (request.Prescriptions is { Count: > 0 })
        {
            record.ReplacePrescriptions(
                BuildPrescriptions(0, request.Prescriptions, utcNow),
                utcNow);
        }

        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            if (request.FinalizeNow)
            {
                record.Finalize(utcNow);
                if (appointment.Status == AppointmentStatus.CheckedIn)
                {
                    appointment.Complete(utcNow);
                }
            }

            await _medicalRecordRepository.AddAsync(record, ct);
            await _unitOfWork.SaveChangesAsync(ct);
        }, cancellationToken);

        _logger.LogInformation(
            "Doctor {DoctorId} saved medical record {MedicalRecordId} for appointment {AppointmentId} (finalized={IsFinalized}).",
            doctorProfile.Id,
            record.Id,
            appointment.Id,
            record.IsFinalized);

        MedicalRecord? reloaded = await _medicalRecordRepository.GetByIdWithDetailsAsync(record.Id, cancellationToken);
        return (reloaded ?? record).ToDto();
    }

    public async Task<Result<MedicalRecordDto>> UpdateMedicalRecordAsync(
        long doctorUserId,
        long medicalRecordId,
        UpdateMedicalRecordRequest request,
        CancellationToken cancellationToken = default)
    {
        Error? validationError = await ValidationHelper.ValidateAsync(_updateMedicalRecordValidator, request, cancellationToken);
        if (validationError is not null)
        {
            return validationError;
        }

        DoctorProfile? doctorProfile = await _doctorProfileRepository.GetByUserIdAsync(doctorUserId, cancellationToken);
        if (doctorProfile is null)
        {
            return Error.NotFound("doctor_profile.not_found", "Doctor profile was not found.");
        }

        MedicalRecord? record = await _medicalRecordRepository.GetByIdWithDetailsAsync(medicalRecordId, cancellationToken);
        if (record is null)
        {
            return Error.NotFound("medical_record.not_found", "Medical record was not found.");
        }

        if (record.DoctorId != doctorProfile.Id)
        {
            return Error.Forbidden("auth.forbidden", "You do not have permission to edit this medical record.");
        }

        if (record.IsFinalized)
        {
            return Error.Conflict(
                "medical_record.already_finalized",
                "This medical record has already been finalized and cannot be modified.");
        }

        DateTimeOffset utcNow = _timeProvider.GetUtcNow();
        record.UpdateDraft(
            request.ChiefComplaint,
            request.DiagnosisSummary,
            request.TreatmentPlan,
            utcNow,
            request.ClinicalFindings,
            request.DiagnosisCode,
            request.DoctorNotes,
            request.FollowUpDate);

        record.ReplacePrescriptions(
            BuildPrescriptions(record.Id, request.Prescriptions, utcNow),
            utcNow);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return record.ToDto();
    }

    public async Task<Result<MedicalRecordDto>> FinalizeMedicalRecordAsync(
        long doctorUserId,
        long medicalRecordId,
        CancellationToken cancellationToken = default)
    {
        DoctorProfile? doctorProfile = await _doctorProfileRepository.GetByUserIdAsync(doctorUserId, cancellationToken);
        if (doctorProfile is null)
        {
            return Error.NotFound("doctor_profile.not_found", "Doctor profile was not found.");
        }

        MedicalRecord? record = await _medicalRecordRepository.GetByIdWithDetailsAsync(medicalRecordId, cancellationToken);
        if (record is null)
        {
            return Error.NotFound("medical_record.not_found", "Medical record was not found.");
        }

        if (record.DoctorId != doctorProfile.Id)
        {
            return Error.Forbidden("auth.forbidden", "You do not have permission to finalize this medical record.");
        }

        if (record.IsFinalized)
        {
            return Error.Conflict(
                "medical_record.already_finalized",
                "This medical record has already been finalized.");
        }

        DateTimeOffset utcNow = _timeProvider.GetUtcNow();
        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            record.Finalize(utcNow);
            if (record.Appointment is { Status: AppointmentStatus.CheckedIn })
            {
                record.Appointment.Complete(utcNow);
            }

            await _unitOfWork.SaveChangesAsync(ct);
        }, cancellationToken);

        _logger.LogInformation(
            "Doctor {DoctorId} finalized medical record {MedicalRecordId} for appointment {AppointmentId}.",
            doctorProfile.Id,
            record.Id,
            record.AppointmentId);

        return record.ToDto();
    }

    public async Task<Result<DoctorAppointmentItemDto>> MarkAppointmentCompletedAsync(
        long doctorUserId,
        long appointmentId,
        CancellationToken cancellationToken = default)
    {
        DoctorProfile? doctorProfile = await _doctorProfileRepository.GetByUserIdAsync(doctorUserId, cancellationToken);
        if (doctorProfile is null)
        {
            return Error.NotFound("doctor_profile.not_found", "Doctor profile was not found.");
        }

        Appointment? appointment = await _appointmentRepository.GetByIdWithDetailsAsync(appointmentId, cancellationToken);
        if (appointment is null)
        {
            return Error.NotFound("appointment.not_found", "Appointment was not found.");
        }

        if (appointment.DoctorId != doctorProfile.Id)
        {
            return Error.Forbidden("auth.forbidden", "You do not have permission to update this appointment.");
        }

        if (appointment.Status == AppointmentStatus.Completed)
        {
            return Error.Conflict("appointment.already_completed", "Appointment is already marked as completed.");
        }

        if (appointment.Status != AppointmentStatus.CheckedIn)
        {
            return Error.Conflict(
                "appointment.not_checked_in",
                $"Only checked-in appointments can be marked as completed (current status: {appointment.Status}).");
        }

        DateTimeOffset utcNow = _timeProvider.GetUtcNow();
        appointment.Complete(utcNow);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return appointment.ToDoctorAppointmentItemDto();
    }

    public async Task<Result<MedicalRecordDto>> GetMedicalRecordForDoctorAsync(
        long doctorUserId,
        long medicalRecordId,
        CancellationToken cancellationToken = default)
    {
        DoctorProfile? doctorProfile = await _doctorProfileRepository.GetByUserIdAsync(doctorUserId, cancellationToken);
        if (doctorProfile is null)
        {
            return Error.NotFound("doctor_profile.not_found", "Doctor profile was not found.");
        }

        MedicalRecord? record = await _medicalRecordRepository.GetByIdWithDetailsAsync(medicalRecordId, cancellationToken);
        if (record is null)
        {
            return Error.NotFound("medical_record.not_found", "Medical record was not found.");
        }

        if (record.DoctorId != doctorProfile.Id)
        {
            return Error.Forbidden("auth.forbidden", "You do not have permission to view this medical record.");
        }

        return record.ToDto();
    }

    public async Task<Result<PagedResult<MedicalRecordSummaryDto>>> GetPatientMedicalRecordsAsync(
        long patientUserId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        int normalizedPage = page < 1 ? 1 : page;
        int normalizedPageSize = pageSize switch
        {
            < 1 => 20,
            > MaxPageSize => MaxPageSize,
            _ => pageSize
        };

        (IReadOnlyList<MedicalRecord> items, int totalCount) =
            await _medicalRecordRepository.GetFinalizedByPatientPagedAsync(
                patientUserId,
                normalizedPage,
                normalizedPageSize,
                cancellationToken);

        var mapped = items.Select(r => r.ToSummaryDto()).ToList();
        return new PagedResult<MedicalRecordSummaryDto>(mapped, totalCount, normalizedPage, normalizedPageSize);
    }

    public async Task<Result<MedicalRecordDto>> GetMedicalRecordForPatientAsync(
        long patientUserId,
        long medicalRecordId,
        CancellationToken cancellationToken = default)
    {
        MedicalRecord? record = await _medicalRecordRepository.GetByIdWithDetailsAsync(medicalRecordId, cancellationToken);
        if (record is null)
        {
            return Error.NotFound("medical_record.not_found", "Medical record was not found.");
        }

        if (record.PatientId != patientUserId)
        {
            return Error.Forbidden("auth.forbidden", "You do not have permission to view this medical record.");
        }

        if (!record.IsFinalized)
        {
            return Error.NotFound("medical_record.not_found", "Medical record is not yet available.");
        }

        return record.ToDto();
    }

    public async Task<Result<PaymentConfirmationDto>> ConfirmPaymentAsync(
        long adminUserId,
        long appointmentId,
        ConfirmPaymentRequest request,
        CancellationToken cancellationToken = default)
    {
        Error? validationError = await ValidationHelper.ValidateAsync(_confirmPaymentValidator, request, cancellationToken);
        if (validationError is not null)
        {
            return validationError;
        }

        Appointment? appointment = await _appointmentRepository.GetByIdWithDetailsAsync(appointmentId, cancellationToken);
        if (appointment is null)
        {
            return Error.NotFound("appointment.not_found", "Appointment was not found.");
        }

        if (appointment.Status == AppointmentStatus.Cancelled)
        {
            return Error.Conflict("appointment.cancelled", "Cannot confirm payment for a cancelled appointment.");
        }

        if (appointment.PaymentStatus == PaymentStatus.Paid)
        {
            return Error.Conflict("payment.already_confirmed", "Payment has already been confirmed for this appointment.");
        }

        DateTimeOffset utcNow = _timeProvider.GetUtcNow();
        appointment.ConfirmPayment(adminUserId, utcNow, request.Note);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Admin {AdminUserId} confirmed payment for appointment {AppointmentId}.",
            adminUserId,
            appointment.Id);

        return new PaymentConfirmationDto(
            appointment.Id,
            appointment.AppointmentCode,
            appointment.PaymentStatus,
            appointment.PaidAt ?? utcNow,
            adminUserId,
            appointment.PaymentNote);
    }

    private async Task<Result<(CheckInToken Token, Appointment Appointment)>> ResolveAndValidateCheckInAsync(
        long actorUserId,
        bool isAdmin,
        QrCheckInRequest request,
        CancellationToken cancellationToken)
    {
        Error? validationError = await ValidationHelper.ValidateAsync(_qrCheckInValidator, request, cancellationToken);
        if (validationError is not null)
        {
            return validationError;
        }

        string? tokenHash = _qrTokenService.HashPayload(request.QrPayload);
        if (tokenHash is null)
        {
            return Error.Validation("qr.invalid_format", "QR payload format is invalid.");
        }

        CheckInToken? token =
            await _checkInTokenRepository.GetByTokenHashWithAppointmentAsync(tokenHash, cancellationToken);

        if (token is null || token.Appointment is null)
        {
            return Error.NotFound("qr.not_found", "QR check-in ticket was not found.");
        }

        Appointment appointment = token.Appointment;

        if (!isAdmin)
        {
            DoctorProfile? doctorProfile = await _doctorProfileRepository.GetByUserIdAsync(actorUserId, cancellationToken);
            if (doctorProfile is null)
            {
                return Error.NotFound("doctor_profile.not_found", "Doctor profile was not found.");
            }

            if (appointment.DoctorId != doctorProfile.Id)
            {
                return Error.Forbidden(
                    "auth.forbidden",
                    "This QR ticket does not belong to one of your assigned appointments.");
            }
        }

        if (token.IsUsed)
        {
            return Error.Conflict("qr.already_used", "This QR ticket has already been used for check-in.");
        }

        if (token.Status == CheckInTokenStatus.Revoked)
        {
            return Error.Conflict("qr.revoked", "This QR ticket has been revoked.");
        }

        if (token.Status == CheckInTokenStatus.Expired)
        {
            return Error.Conflict("qr.expired", "This QR ticket has expired.");
        }

        if (appointment.Status == AppointmentStatus.CheckedIn)
        {
            return Error.Conflict("qr.already_used", "This appointment has already been checked in.");
        }

        if (appointment.Status != AppointmentStatus.Confirmed)
        {
            return Error.Conflict(
                "appointment.invalid_status_for_check_in",
                $"Appointment cannot be checked in from status '{appointment.Status}'.");
        }

        DateTimeOffset utcNow = _timeProvider.GetUtcNow();
        DateOnly clinicToday = _qrTokenService.GetClinicDate(utcNow);
        if (clinicToday != appointment.AppointmentDate)
        {
            var extensions = new Dictionary<string, object?>
            {
                ["appointmentDate"] = appointment.AppointmentDate.ToString("yyyy-MM-dd"),
                ["todayDate"] = clinicToday.ToString("yyyy-MM-dd")
            };

            return new Error(
                "qr.wrong_appointment_date",
                $"QR ticket is only valid on the appointment date ({appointment.AppointmentDate:yyyy-MM-dd}).",
                ErrorType.Conflict,
                extensions);
        }

        if (token.IsExpired(utcNow))
        {
            return Error.Conflict("qr.expired", "This QR ticket has expired.");
        }

        return (token, appointment);
    }

    private static List<Prescription> BuildPrescriptions(
        long medicalRecordId,
        IReadOnlyList<PrescriptionItemRequest>? items,
        DateTimeOffset utcNow)
    {
        if (items is null || items.Count == 0)
        {
            return [];
        }

        return items
            .Select(item => Prescription.Create(
                medicalRecordId,
                item.MedicationName,
                item.Dosage,
                item.Frequency,
                item.DurationDays,
                utcNow,
                item.Instructions))
            .ToList();
    }
}
