using ClinicHub.Domain.Common;
using ClinicHub.Domain.Enums;

namespace ClinicHub.Domain.Entities;

/// <summary>
/// Minimal appointment entity bridging Role 3 (scheduling/booking) with Role 4 (QR check-in, medical records, and payment confirmation).
/// </summary>
public sealed class Appointment : AuditableEntity
{
    private Appointment()
    {
    }

    public string AppointmentCode { get; private set; } = string.Empty;
    public long PatientId { get; private set; }
    public long DoctorId { get; private set; }
    public long? ScheduleSlotId { get; private set; }
    public long? MedicalServiceId { get; private set; }
    public DateOnly AppointmentDate { get; private set; }
    public DateTimeOffset StartTimeUtc { get; private set; }
    public DateTimeOffset EndTimeUtc { get; private set; }
    public AppointmentStatus Status { get; private set; }
    public PaymentStatus PaymentStatus { get; private set; }
    public DateTimeOffset? PaidAt { get; private set; }
    public long? PaidConfirmedByUserId { get; private set; }
    public string? PaymentNote { get; private set; }
    public string? SymptomsNote { get; private set; }
    public DateTimeOffset? CheckedInAt { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }
    public DateTimeOffset? CancelledAt { get; private set; }
    public string? CancelReason { get; private set; }

    public User? Patient { get; private set; }
    public DoctorProfile? Doctor { get; private set; }
    public ScheduleSlot? ScheduleSlot { get; private set; }
    public MedicalService? MedicalService { get; private set; }
    public MedicalRecord? MedicalRecord { get; private set; }
    public ICollection<CheckInToken> CheckInTokens { get; private set; } = new List<CheckInToken>();

    public static Appointment Create(
        string appointmentCode,
        long patientId,
        long doctorId,
        DateOnly appointmentDate,
        DateTimeOffset startTimeUtc,
        DateTimeOffset endTimeUtc,
        DateTimeOffset utcNow,
        long? medicalServiceId = null,
        string? symptomsNote = null,
        long? scheduleSlotId = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(appointmentCode);
        if (patientId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(patientId), "PatientId must be positive.");
        }

        if (doctorId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(doctorId), "DoctorId must be positive.");
        }

        if (endTimeUtc <= startTimeUtc)
        {
            throw new ArgumentException("EndTimeUtc must be after StartTimeUtc.", nameof(endTimeUtc));
        }

        var appointment = new Appointment
        {
            AppointmentCode = appointmentCode.Trim().ToUpperInvariant(),
            PatientId = patientId,
            DoctorId = doctorId,
            ScheduleSlotId = scheduleSlotId,
            MedicalServiceId = medicalServiceId,
            AppointmentDate = appointmentDate,
            StartTimeUtc = startTimeUtc,
            EndTimeUtc = endTimeUtc,
            Status = AppointmentStatus.Confirmed,
            PaymentStatus = PaymentStatus.Unpaid,
            SymptomsNote = string.IsNullOrWhiteSpace(symptomsNote) ? null : symptomsNote.Trim()
        };

        appointment.SetCreatedAudit(utcNow);
        return appointment;
    }

    public void CheckIn(DateTimeOffset utcNow)
    {
        if (Status != AppointmentStatus.Confirmed)
        {
            throw new InvalidOperationException($"Cannot check in an appointment in status '{Status}'.");
        }

        Status = AppointmentStatus.CheckedIn;
        CheckedInAt = utcNow;
        SetUpdatedAudit(utcNow);
    }

    public void Complete(DateTimeOffset utcNow)
    {
        if (Status != AppointmentStatus.CheckedIn)
        {
            throw new InvalidOperationException($"Cannot complete an appointment in status '{Status}'.");
        }

        Status = AppointmentStatus.Completed;
        CompletedAt = utcNow;
        SetUpdatedAudit(utcNow);
    }

    public void ConfirmPayment(long adminUserId, DateTimeOffset utcNow, string? note = null)
    {
        if (adminUserId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(adminUserId), "AdminUserId must be positive.");
        }

        if (Status == AppointmentStatus.Cancelled)
        {
            throw new InvalidOperationException("Cannot confirm payment for a cancelled appointment.");
        }

        if (PaymentStatus == PaymentStatus.Paid)
        {
            throw new InvalidOperationException("Payment has already been confirmed for this appointment.");
        }

        PaymentStatus = PaymentStatus.Paid;
        PaidAt = utcNow;
        PaidConfirmedByUserId = adminUserId;
        PaymentNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        SetUpdatedAudit(utcNow);
    }

    public void Cancel(DateTimeOffset utcNow, string? reason = null)
    {
        if (Status != AppointmentStatus.Confirmed)
        {
            throw new InvalidOperationException($"Cannot cancel an appointment in status '{Status}'.");
        }

        Status = AppointmentStatus.Cancelled;
        CancelledAt = utcNow;
        CancelReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        SetUpdatedAudit(utcNow);
    }

    public void MarkNoShow(DateTimeOffset utcNow)
    {
        if (Status != AppointmentStatus.Confirmed)
        {
            throw new InvalidOperationException($"Cannot mark an appointment in status '{Status}' as NoShow.");
        }

        Status = AppointmentStatus.NoShow;
        SetUpdatedAudit(utcNow);
    }
}
