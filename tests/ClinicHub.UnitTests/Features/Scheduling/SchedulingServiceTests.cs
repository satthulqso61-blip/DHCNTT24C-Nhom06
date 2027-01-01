using ClinicHub.Application.Common.Interfaces;
using ClinicHub.Application.Common.Options;
using ClinicHub.Application.Features.Scheduling;
using ClinicHub.Domain.Common;
using ClinicHub.Domain.Entities;
using ClinicHub.Domain.Enums;
using ClinicHub.UnitTests.Common;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;
using Shouldly;
using Xunit;

namespace ClinicHub.UnitTests.Features.Scheduling;

public sealed class SchedulingServiceTests
{
    private static readonly DateTimeOffset FixedUtcNow = new(2026, 11, 26, 8, 0, 0, TimeSpan.Zero);

    private readonly IScheduleSlotRepository _slotRepository = Substitute.For<IScheduleSlotRepository>();
    private readonly IAppointmentRepository _appointmentRepository = Substitute.For<IAppointmentRepository>();
    private readonly IDoctorProfileRepository _doctorProfileRepository = Substitute.For<IDoctorProfileRepository>();
    private readonly IUserRepository _userRepository = Substitute.For<IUserRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly FakeTimeProvider _timeProvider = new(FixedUtcNow);
    private readonly SchedulingService _sut;

    public SchedulingServiceTests()
    {
        _unitOfWork.ExecuteInTransactionAsync(Arg.Any<Func<CancellationToken, Task>>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<Func<CancellationToken, Task>>()(call.Arg<CancellationToken>()));

        _unitOfWork.TrySaveChangesAsync(Arg.Any<CancellationToken>()).Returns(true);

        _sut = new SchedulingService(
            _slotRepository,
            _appointmentRepository,
            _doctorProfileRepository,
            _userRepository,
            _unitOfWork,
            _timeProvider,
            Options.Create(new BookingPolicyOptions()),
            new CreateScheduleSlotRequestValidator(),
            new BatchCreateScheduleSlotsRequestValidator(),
            new UpdateScheduleSlotRequestValidator(),
            new CreateAppointmentRequestValidator(),
            new AdminCreateAppointmentRequestValidator(),
            NullLogger<SchedulingService>.Instance);
    }

    [Fact]
    public async Task BookAppointmentAsync_WhenUserIsBookingLocked_ReturnsForbidden()
    {
        User patient = User.Create("Patient", "p@clinichub.vn", "HASH", UserRole.PATIENT, FixedUtcNow);
        patient.IncrementLateCancelCount(FixedUtcNow, threshold: 1, lockDays: 7);
        _userRepository.GetByIdAsync(10, Arg.Any<CancellationToken>()).Returns(patient);

        Result<AppointmentDto> result = await _sut.BookAppointmentAsync(
            10,
            new CreateAppointmentRequest(100),
            CancellationToken.None);

        result.IsFailure.ShouldBeTrue();
        result.Error.Type.ShouldBe(ErrorType.Forbidden);
        result.Error.Code.ShouldBe("booking.user_locked");
    }

    [Fact]
    public async Task BookAppointmentAsync_WhenSlotAlreadyBooked_ReturnsConflict()
    {
        User patient = User.Create("Patient", "p@clinichub.vn", "HASH", UserRole.PATIENT, FixedUtcNow);
        _userRepository.GetByIdAsync(10, Arg.Any<CancellationToken>()).Returns(patient);

        ScheduleSlot slot = ScheduleSlot.Create(
            2,
            new DateOnly(2026, 11, 27),
            FixedUtcNow.AddDays(1),
            FixedUtcNow.AddDays(1).AddMinutes(30),
            FixedUtcNow);
        slot.MarkBooked(FixedUtcNow);

        _slotRepository.GetByIdWithDoctorAsync(100, Arg.Any<CancellationToken>()).Returns(slot);

        Result<AppointmentDto> result = await _sut.BookAppointmentAsync(
            10,
            new CreateAppointmentRequest(100),
            CancellationToken.None);

        result.IsFailure.ShouldBeTrue();
        result.Error.Type.ShouldBe(ErrorType.Conflict);
        result.Error.Code.ShouldBe("slot.already_booked");
    }

    [Fact]
    public async Task BookAppointmentAsync_WhenConcurrencyConflictOnSave_ReturnsConflict()
    {
        User patient = User.Create("Patient", "p@clinichub.vn", "HASH", UserRole.PATIENT, FixedUtcNow);
        _userRepository.GetByIdAsync(10, Arg.Any<CancellationToken>()).Returns(patient);

        ScheduleSlot slot = ScheduleSlot.Create(
            2,
            new DateOnly(2026, 11, 27),
            FixedUtcNow.AddDays(1),
            FixedUtcNow.AddDays(1).AddMinutes(30),
            FixedUtcNow);

        _slotRepository.GetByIdWithDoctorAsync(100, Arg.Any<CancellationToken>()).Returns(slot);
        _appointmentRepository.HasActiveAppointmentForSlotAsync(slot.Id, Arg.Any<CancellationToken>()).Returns(false);
        _unitOfWork.TrySaveChangesAsync(Arg.Any<CancellationToken>()).Returns(false);

        Result<AppointmentDto> result = await _sut.BookAppointmentAsync(
            10,
            new CreateAppointmentRequest(100),
            CancellationToken.None);

        result.IsFailure.ShouldBeTrue();
        result.Error.Type.ShouldBe(ErrorType.Conflict);
        result.Error.Code.ShouldBe("slot.already_booked");
    }

    [Fact]
    public async Task BookAppointmentAsync_ValidSlot_MarksSlotBookedAndCreatesAppointment()
    {
        User patient = User.Create("Patient", "p@clinichub.vn", "HASH", UserRole.PATIENT, FixedUtcNow);
        _userRepository.GetByIdAsync(10, Arg.Any<CancellationToken>()).Returns(patient);

        ScheduleSlot slot = ScheduleSlot.Create(
            2,
            new DateOnly(2026, 11, 27),
            FixedUtcNow.AddDays(1),
            FixedUtcNow.AddDays(1).AddMinutes(30),
            FixedUtcNow);

        _slotRepository.GetByIdWithDoctorAsync(100, Arg.Any<CancellationToken>()).Returns(slot);
        _appointmentRepository.HasActiveAppointmentForSlotAsync(slot.Id, Arg.Any<CancellationToken>()).Returns(false);

        Result<AppointmentDto> result = await _sut.BookAppointmentAsync(
            10,
            new CreateAppointmentRequest(100, SymptomsNote: "Ho nhẹ"),
            CancellationToken.None);

        result.IsSuccess.ShouldBeTrue();
        slot.Status.ShouldBe(ScheduleSlotStatus.Booked);
        result.Value.Status.ShouldBe(AppointmentStatus.Confirmed);
        await _appointmentRepository.Received(1).AddAsync(Arg.Any<Appointment>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CancelMyAppointmentAsync_WithinLateCancelWindow_IncrementsLateCancelCountAndReleasesSlot()
    {
        User patient = User.Create("Patient", "p@clinichub.vn", "HASH", UserRole.PATIENT, FixedUtcNow);
        _userRepository.GetByIdAsync(10, Arg.Any<CancellationToken>()).Returns(patient);

        ScheduleSlot slot = ScheduleSlot.Create(
            2,
            new DateOnly(2026, 11, 26),
            FixedUtcNow.AddMinutes(90),
            FixedUtcNow.AddMinutes(120),
            FixedUtcNow.AddDays(-1));
        slot.MarkBooked(FixedUtcNow.AddDays(-1));

        Appointment appointment = Appointment.Create(
            "APT-20261126-001",
            10,
            2,
            new DateOnly(2026, 11, 26),
            FixedUtcNow.AddMinutes(90),
            FixedUtcNow.AddMinutes(120),
            FixedUtcNow.AddDays(-1),
            scheduleSlotId: slot.Id);

        _appointmentRepository.GetByIdWithDetailsAsync(55, Arg.Any<CancellationToken>()).Returns(appointment);
        _slotRepository.GetByIdAsync(slot.Id, Arg.Any<CancellationToken>()).Returns(slot);

        Result<CancelAppointmentResultDto> result = await _sut.CancelMyAppointmentAsync(
            10,
            55,
            new CancelAppointmentRequest("Bận đột xuất"),
            CancellationToken.None);

        result.IsSuccess.ShouldBeTrue();
        result.Value.IsLateCancel.ShouldBeTrue();
        result.Value.LateCancelCount.ShouldBe(1);
        result.Value.BookingLockedUntilUtc.ShouldBeNull();
        appointment.Status.ShouldBe(AppointmentStatus.Cancelled);
        slot.Status.ShouldBe(ScheduleSlotStatus.Available);
    }

    [Fact]
    public async Task CancelMyAppointmentAsync_ThirdLateCancel_LocksBookingFor7Days()
    {
        User patient = User.Create("Patient", "p@clinichub.vn", "HASH", UserRole.PATIENT, FixedUtcNow);
        patient.IncrementLateCancelCount(FixedUtcNow.AddDays(-5));
        patient.IncrementLateCancelCount(FixedUtcNow.AddDays(-2));
        _userRepository.GetByIdAsync(10, Arg.Any<CancellationToken>()).Returns(patient);

        Appointment appointment = Appointment.Create(
            "APT-20261126-002",
            10,
            2,
            new DateOnly(2026, 11, 26),
            FixedUtcNow.AddMinutes(45),
            FixedUtcNow.AddMinutes(75),
            FixedUtcNow.AddDays(-1));

        _appointmentRepository.GetByIdWithDetailsAsync(56, Arg.Any<CancellationToken>()).Returns(appointment);

        Result<CancelAppointmentResultDto> result = await _sut.CancelMyAppointmentAsync(
            10,
            56,
            new CancelAppointmentRequest("Hủy lần 3"),
            CancellationToken.None);

        result.IsSuccess.ShouldBeTrue();
        result.Value.IsLateCancel.ShouldBeTrue();
        result.Value.LateCancelCount.ShouldBe(3);
        result.Value.BookingLockedUntilUtc.ShouldBe(FixedUtcNow.AddDays(7));
    }

    [Fact]
    public async Task DeleteScheduleSlotAsync_WhenSlotIsBooked_ReturnsConflict()
    {
        DoctorProfile profile = DoctorProfile.Create(5, 1, "BS.CKI", 5, "Bio", FixedUtcNow);
        typeof(AuditableEntity).GetProperty(nameof(AuditableEntity.Id))!.SetValue(profile, 2L);
        _doctorProfileRepository.GetByUserIdAsync(5, Arg.Any<CancellationToken>()).Returns(profile);

        ScheduleSlot slot = ScheduleSlot.Create(
            profile.Id,
            new DateOnly(2026, 11, 27),
            FixedUtcNow.AddDays(1),
            FixedUtcNow.AddDays(1).AddMinutes(30),
            FixedUtcNow);
        slot.MarkBooked(FixedUtcNow);

        _slotRepository.GetByIdWithDoctorAsync(99, Arg.Any<CancellationToken>()).Returns(slot);

        Result result = await _sut.DeleteScheduleSlotAsync(5, isAdmin: false, 99, CancellationToken.None);

        result.IsFailure.ShouldBeTrue();
        result.Error.Type.ShouldBe(ErrorType.Conflict);
        result.Error.Code.ShouldBe("schedule.slot_booked");
    }

    [Fact]
    public async Task BatchCreateScheduleSlotsAsync_ValidShift_CreatesExpectedNumberOfSlots()
    {
        DoctorProfile profile = DoctorProfile.Create(5, 1, "BS.CKI", 5, "Bio", FixedUtcNow);
        typeof(AuditableEntity).GetProperty(nameof(AuditableEntity.Id))!.SetValue(profile, 2L);
        _doctorProfileRepository.GetByUserIdAsync(5, Arg.Any<CancellationToken>()).Returns(profile);
        _slotRepository.GetByDoctorAndDateRangeAsync(
            profile.Id,
            new DateOnly(2026, 11, 27),
            new DateOnly(2026, 11, 27),
            null,
            Arg.Any<CancellationToken>())
            .Returns([]);

        Result<BatchCreateSlotsResultDto> result = await _sut.BatchCreateScheduleSlotsAsync(
            5,
            isAdmin: false,
            new BatchCreateScheduleSlotsRequest(
                new DateOnly(2026, 11, 27),
                "08:00",
                "10:00",
                30),
            CancellationToken.None);

        result.IsSuccess.ShouldBeTrue();
        result.Value.SkippedOverlapCount.ShouldBe(0);
        await _slotRepository.Received(1).AddRangeAsync(
            Arg.Is<IEnumerable<ScheduleSlot>>(slots => slots.Count() == 4),
            Arg.Any<CancellationToken>());
    }
}
