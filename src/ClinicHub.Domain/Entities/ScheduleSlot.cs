using ClinicHub.Domain.Common;
using ClinicHub.Domain.Enums;

namespace ClinicHub.Domain.Entities;

/// <summary>
/// Represents a single bookable time slot in a doctor's work schedule.
/// </summary>
public sealed class ScheduleSlot : AuditableEntity
{
    private ScheduleSlot()
    {
    }

    public long DoctorId { get; private set; }
    public DateOnly WorkDate { get; private set; }
    public DateTimeOffset StartTimeUtc { get; private set; }
    public DateTimeOffset EndTimeUtc { get; private set; }
    public ScheduleSlotStatus Status { get; private set; }

    public DoctorProfile? Doctor { get; private set; }
    public ICollection<Appointment> Appointments { get; private set; } = new List<Appointment>();

    public static ScheduleSlot Create(
        long doctorId,
        DateOnly workDate,
        DateTimeOffset startTimeUtc,
        DateTimeOffset endTimeUtc,
        DateTimeOffset utcNow)
    {
        if (doctorId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(doctorId), "DoctorId must be positive.");
        }

        if (endTimeUtc <= startTimeUtc)
        {
            throw new ArgumentException("EndTimeUtc must be after StartTimeUtc.", nameof(endTimeUtc));
        }

        var slot = new ScheduleSlot
        {
            DoctorId = doctorId,
            WorkDate = workDate,
            StartTimeUtc = startTimeUtc,
            EndTimeUtc = endTimeUtc,
            Status = ScheduleSlotStatus.Available
        };

        slot.SetCreatedAudit(utcNow);
        return slot;
    }

    public void UpdateTimeRange(
        DateTimeOffset startTimeUtc,
        DateTimeOffset endTimeUtc,
        DateTimeOffset utcNow)
    {
        if (Status == ScheduleSlotStatus.Booked)
        {
            throw new InvalidOperationException("Cannot modify time range of a booked schedule slot.");
        }

        if (endTimeUtc <= startTimeUtc)
        {
            throw new ArgumentException("EndTimeUtc must be after StartTimeUtc.", nameof(endTimeUtc));
        }

        StartTimeUtc = startTimeUtc;
        EndTimeUtc = endTimeUtc;
        SetUpdatedAudit(utcNow);
    }

    public void Lock(DateTimeOffset utcNow)
    {
        if (Status == ScheduleSlotStatus.Booked)
        {
            throw new InvalidOperationException("Cannot lock a slot that already has an active booking.");
        }

        if (Status == ScheduleSlotStatus.Locked)
        {
            return;
        }

        Status = ScheduleSlotStatus.Locked;
        SetUpdatedAudit(utcNow);
    }

    public void Unlock(DateTimeOffset utcNow)
    {
        if (Status == ScheduleSlotStatus.Booked)
        {
            throw new InvalidOperationException("Cannot unlock a booked slot.");
        }

        if (Status == ScheduleSlotStatus.Available)
        {
            return;
        }

        Status = ScheduleSlotStatus.Available;
        SetUpdatedAudit(utcNow);
    }

    public void MarkBooked(DateTimeOffset utcNow)
    {
        if (Status != ScheduleSlotStatus.Available)
        {
            throw new InvalidOperationException($"Cannot book a slot in status '{Status}'.");
        }

        Status = ScheduleSlotStatus.Booked;
        SetUpdatedAudit(utcNow);
    }

    public void ReleaseBooking(DateTimeOffset utcNow)
    {
        if (Status != ScheduleSlotStatus.Booked)
        {
            return;
        }

        Status = ScheduleSlotStatus.Available;
        SetUpdatedAudit(utcNow);
    }
}
