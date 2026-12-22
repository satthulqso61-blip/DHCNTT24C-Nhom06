using ClinicHub.Application.Common.Models;
using ClinicHub.Domain.Common;

namespace ClinicHub.Application.Features.Visits;

public interface IVisitService
{
    // Patient: QR tickets
    Task<Result<QrTicketDto>> IssueQrTicketAsync(
        long patientUserId,
        long appointmentId,
        CancellationToken cancellationToken = default);

    // Doctor / Admin: QR check-in
    Task<Result<QrVerificationDto>> VerifyQrCheckInAsync(
        long actorUserId,
        bool isAdmin,
        QrCheckInRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<CheckInResultDto>> ConfirmQrCheckInAsync(
        long actorUserId,
        bool isAdmin,
        QrCheckInRequest request,
        CancellationToken cancellationToken = default);

    // Doctor: daily patient queue & medical records
    Task<Result<IReadOnlyList<DoctorAppointmentItemDto>>> GetDoctorAppointmentsByDateAsync(
        long doctorUserId,
        DateOnly? date,
        CancellationToken cancellationToken = default);

    Task<Result<MedicalRecordDto>> SaveMedicalRecordAsync(
        long doctorUserId,
        SaveMedicalRecordRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<MedicalRecordDto>> UpdateMedicalRecordAsync(
        long doctorUserId,
        long medicalRecordId,
        UpdateMedicalRecordRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<MedicalRecordDto>> FinalizeMedicalRecordAsync(
        long doctorUserId,
        long medicalRecordId,
        CancellationToken cancellationToken = default);

    Task<Result<DoctorAppointmentItemDto>> MarkAppointmentCompletedAsync(
        long doctorUserId,
        long appointmentId,
        CancellationToken cancellationToken = default);

    Task<Result<MedicalRecordDto>> GetMedicalRecordForDoctorAsync(
        long doctorUserId,
        long medicalRecordId,
        CancellationToken cancellationToken = default);

    // Patient: own medical records
    Task<Result<PagedResult<MedicalRecordSummaryDto>>> GetPatientMedicalRecordsAsync(
        long patientUserId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<Result<MedicalRecordDto>> GetMedicalRecordForPatientAsync(
        long patientUserId,
        long medicalRecordId,
        CancellationToken cancellationToken = default);

    // Admin: payment confirmation
    Task<Result<PaymentConfirmationDto>> ConfirmPaymentAsync(
        long adminUserId,
        long appointmentId,
        ConfirmPaymentRequest request,
        CancellationToken cancellationToken = default);
}
