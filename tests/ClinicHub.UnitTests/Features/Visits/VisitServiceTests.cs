using System.Reflection;
using ClinicHub.Application.Common.Interfaces;
using ClinicHub.Application.Features.Visits;
using ClinicHub.Domain.Common;
using ClinicHub.Domain.Entities;
using ClinicHub.Domain.Enums;
using ClinicHub.UnitTests.Common;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Shouldly;
using Xunit;

namespace ClinicHub.UnitTests.Features.Visits;

public sealed class VisitServiceTests
{
    // 2026-12-20 03:00:00 UTC == 2026-12-20 10:00:00 Asia/Ho_Chi_Minh (UTC+7)
    private static readonly DateTimeOffset FixedUtcNow = new(2026, 12, 20, 3, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly ClinicToday = new(2026, 12, 20);
    private static readonly DateTimeOffset DayStartUtc = new(2026, 12, 19, 17, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset DayEndUtc = new(2026, 12, 20, 17, 0, 0, TimeSpan.Zero);

    private readonly IAppointmentRepository _appointmentRepository = Substitute.For<IAppointmentRepository>();
    private readonly ICheckInTokenRepository _checkInTokenRepository = Substitute.For<ICheckInTokenRepository>();
    private readonly IMedicalRecordRepository _medicalRecordRepository = Substitute.For<IMedicalRecordRepository>();
    private readonly IDoctorProfileRepository _doctorProfileRepository = Substitute.For<IDoctorProfileRepository>();
    private readonly IQrTokenService _qrTokenService = Substitute.For<IQrTokenService>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly FakeTimeProvider _timeProvider = new(FixedUtcNow);
    private readonly VisitService _sut;

    public VisitServiceTests()
    {
        _unitOfWork.ExecuteInTransactionAsync(Arg.Any<Func<CancellationToken, Task>>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<Func<CancellationToken, Task>>()(call.Arg<CancellationToken>()));

        _qrTokenService.GetClinicDate(Arg.Any<DateTimeOffset>())
            .Returns(call => DateOnly.FromDateTime(call.Arg<DateTimeOffset>().ToOffset(TimeSpan.FromHours(7)).DateTime));

        _qrTokenService.GetDayWindowUtc(Arg.Any<DateOnly>())
            .Returns(call =>
            {
                DateOnly d = call.Arg<DateOnly>();
                var start = new DateTimeOffset(d.ToDateTime(TimeOnly.MinValue), TimeSpan.FromHours(7)).ToUniversalTime();
                return (start, start.AddDays(1));
            });

        _qrTokenService.GeneratePayload().Returns("CH1:sample-opaque-token-123456");
        _qrTokenService.HashPayload("CH1:sample-opaque-token-123456").Returns("HASH_VALID_TOKEN");

        _sut = new VisitService(
            _appointmentRepository,
            _checkInTokenRepository,
            _medicalRecordRepository,
            _doctorProfileRepository,
            _qrTokenService,
            _unitOfWork,
            _timeProvider,
            new QrCheckInRequestValidator(),
            new SaveMedicalRecordRequestValidator(),
            new UpdateMedicalRecordRequestValidator(),
            new ConfirmPaymentRequestValidator(),
            NullLogger<VisitService>.Instance);
    }

    [Fact]
    public async Task IssueQrTicketAsync_ConfirmedAppointmentOwnedByPatient_RevokesOldAndIssuesNewToken()
    {
        Appointment appointment = CreateAppointment(id: 100, patientId: 10, doctorId: 20, ClinicToday);
        CheckInToken oldToken = CheckInToken.Create(100, "OLD_HASH", DayStartUtc, DayEndUtc, FixedUtcNow.AddHours(-1));

        _appointmentRepository.GetByIdWithDetailsAsync(100, Arg.Any<CancellationToken>()).Returns(appointment);
        _checkInTokenRepository.GetActiveTokensByAppointmentIdAsync(100, Arg.Any<CancellationToken>())
            .Returns([oldToken]);

        Result<QrTicketDto> result = await _sut.IssueQrTicketAsync(patientUserId: 10, appointmentId: 100);

        result.IsSuccess.ShouldBeTrue();
        result.Value.QrPayload.ShouldBe("CH1:sample-opaque-token-123456");
        result.Value.AppointmentDate.ShouldBe(ClinicToday);
        result.Value.Status.ShouldBe(CheckInTokenStatus.Active);
        oldToken.Status.ShouldBe(CheckInTokenStatus.Revoked);
        await _checkInTokenRepository.Received(1).AddAsync(Arg.Any<CheckInToken>(), Arg.Any<CancellationToken>());
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task IssueQrTicketAsync_OtherPatient_ReturnsForbidden()
    {
        Appointment appointment = CreateAppointment(id: 100, patientId: 10, doctorId: 20, ClinicToday);
        _appointmentRepository.GetByIdWithDetailsAsync(100, Arg.Any<CancellationToken>()).Returns(appointment);

        Result<QrTicketDto> result = await _sut.IssueQrTicketAsync(patientUserId: 99, appointmentId: 100);

        result.IsFailure.ShouldBeTrue();
        result.Error.Type.ShouldBe(ErrorType.Forbidden);
    }

    [Fact]
    public async Task ConfirmQrCheckInAsync_ValidTokenOnExactAppointmentDate_ChecksInAndMarksTokenUsed()
    {
        DoctorProfile doctorProfile = CreateDoctorProfile(id: 20, userId: 200);
        Appointment appointment = CreateAppointment(id: 100, patientId: 10, doctorId: 20, ClinicToday);
        CheckInToken token = CreateCheckInToken(id: 50, appointment, "HASH_VALID_TOKEN", DayStartUtc, DayEndUtc);

        _doctorProfileRepository.GetByUserIdAsync(200, Arg.Any<CancellationToken>()).Returns(doctorProfile);
        _checkInTokenRepository.GetByTokenHashWithAppointmentAsync("HASH_VALID_TOKEN", Arg.Any<CancellationToken>())
            .Returns(token);

        Result<CheckInResultDto> result = await _sut.ConfirmQrCheckInAsync(
            actorUserId: 200,
            isAdmin: false,
            new QrCheckInRequest("CH1:sample-opaque-token-123456"));

        result.IsSuccess.ShouldBeTrue();
        result.Value.Status.ShouldBe(AppointmentStatus.CheckedIn);
        result.Value.CheckedInAtUtc.ShouldBe(FixedUtcNow);
        token.Status.ShouldBe(CheckInTokenStatus.Used);
        token.UsedAt.ShouldBe(FixedUtcNow);
        token.UsedByStaffId.ShouldBe(200);
        appointment.Status.ShouldBe(AppointmentStatus.CheckedIn);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ConfirmQrCheckInAsync_WrongAppointmentDate_ReturnsConflict()
    {
        DateOnly tomorrow = ClinicToday.AddDays(1);
        DoctorProfile doctorProfile = CreateDoctorProfile(id: 20, userId: 200);
        Appointment appointment = CreateAppointment(id: 100, patientId: 10, doctorId: 20, tomorrow);
        var tomorrowStartUtc = DayStartUtc.AddDays(1);
        var tomorrowEndUtc = DayEndUtc.AddDays(1);
        CheckInToken token = CreateCheckInToken(id: 50, appointment, "HASH_VALID_TOKEN", tomorrowStartUtc, tomorrowEndUtc);

        _doctorProfileRepository.GetByUserIdAsync(200, Arg.Any<CancellationToken>()).Returns(doctorProfile);
        _checkInTokenRepository.GetByTokenHashWithAppointmentAsync("HASH_VALID_TOKEN", Arg.Any<CancellationToken>())
            .Returns(token);

        Result<CheckInResultDto> result = await _sut.ConfirmQrCheckInAsync(
            actorUserId: 200,
            isAdmin: false,
            new QrCheckInRequest("CH1:sample-opaque-token-123456"));

        result.IsFailure.ShouldBeTrue();
        result.Error.Type.ShouldBe(ErrorType.Conflict);
        result.Error.Code.ShouldBe("qr.wrong_appointment_date");
        token.Status.ShouldBe(CheckInTokenStatus.Active);
        appointment.Status.ShouldBe(AppointmentStatus.Confirmed);
    }

    [Fact]
    public async Task ConfirmQrCheckInAsync_AlreadyUsedToken_RejectsSecondCheckIn()
    {
        DoctorProfile doctorProfile = CreateDoctorProfile(id: 20, userId: 200);
        Appointment appointment = CreateAppointment(id: 100, patientId: 10, doctorId: 20, ClinicToday);
        CheckInToken token = CreateCheckInToken(id: 50, appointment, "HASH_VALID_TOKEN", DayStartUtc, DayEndUtc);
        token.MarkUsed(staffId: 200, utcNow: FixedUtcNow.AddMinutes(-10));
        appointment.CheckIn(FixedUtcNow.AddMinutes(-10));

        _doctorProfileRepository.GetByUserIdAsync(200, Arg.Any<CancellationToken>()).Returns(doctorProfile);
        _checkInTokenRepository.GetByTokenHashWithAppointmentAsync("HASH_VALID_TOKEN", Arg.Any<CancellationToken>())
            .Returns(token);

        Result<CheckInResultDto> result = await _sut.ConfirmQrCheckInAsync(
            actorUserId: 200,
            isAdmin: false,
            new QrCheckInRequest("CH1:sample-opaque-token-123456"));

        result.IsFailure.ShouldBeTrue();
        result.Error.Type.ShouldBe(ErrorType.Conflict);
        result.Error.Code.ShouldBe("qr.already_used");
    }

    [Fact]
    public async Task ConfirmQrCheckInAsync_RevokedToken_ReturnsConflict()
    {
        DoctorProfile doctorProfile = CreateDoctorProfile(id: 20, userId: 200);
        Appointment appointment = CreateAppointment(id: 100, patientId: 10, doctorId: 20, ClinicToday);
        CheckInToken token = CreateCheckInToken(id: 50, appointment, "HASH_VALID_TOKEN", DayStartUtc, DayEndUtc);
        token.Revoke(FixedUtcNow.AddMinutes(-5));

        _doctorProfileRepository.GetByUserIdAsync(200, Arg.Any<CancellationToken>()).Returns(doctorProfile);
        _checkInTokenRepository.GetByTokenHashWithAppointmentAsync("HASH_VALID_TOKEN", Arg.Any<CancellationToken>())
            .Returns(token);

        Result<CheckInResultDto> result = await _sut.ConfirmQrCheckInAsync(
            actorUserId: 200,
            isAdmin: false,
            new QrCheckInRequest("CH1:sample-opaque-token-123456"));

        result.IsFailure.ShouldBeTrue();
        result.Error.Type.ShouldBe(ErrorType.Conflict);
        result.Error.Code.ShouldBe("qr.revoked");
    }

    [Fact]
    public async Task ConfirmQrCheckInAsync_ExpiredToken_ReturnsConflict()
    {
        DoctorProfile doctorProfile = CreateDoctorProfile(id: 20, userId: 200);
        Appointment appointment = CreateAppointment(id: 100, patientId: 10, doctorId: 20, ClinicToday);
        CheckInToken token = CreateCheckInToken(
            id: 50,
            appointment,
            "HASH_VALID_TOKEN",
            DayStartUtc,
            FixedUtcNow.AddMinutes(-1));

        _doctorProfileRepository.GetByUserIdAsync(200, Arg.Any<CancellationToken>()).Returns(doctorProfile);
        _checkInTokenRepository.GetByTokenHashWithAppointmentAsync("HASH_VALID_TOKEN", Arg.Any<CancellationToken>())
            .Returns(token);

        Result<CheckInResultDto> result = await _sut.ConfirmQrCheckInAsync(
            actorUserId: 200,
            isAdmin: false,
            new QrCheckInRequest("CH1:sample-opaque-token-123456"));

        result.IsFailure.ShouldBeTrue();
        result.Error.Type.ShouldBe(ErrorType.Conflict);
        result.Error.Code.ShouldBe("qr.expired");
    }

    [Fact]
    public async Task ConfirmQrCheckInAsync_InvalidFormat_ReturnsValidationError()
    {
        _qrTokenService.HashPayload("INVALID_PAYLOAD").Returns((string?)null);

        Result<CheckInResultDto> result = await _sut.ConfirmQrCheckInAsync(
            actorUserId: 200,
            isAdmin: true,
            new QrCheckInRequest("INVALID_PAYLOAD"));

        result.IsFailure.ShouldBeTrue();
        result.Error.Type.ShouldBe(ErrorType.Validation);
        result.Error.Code.ShouldBe("qr.invalid_format");
    }

    [Fact]
    public async Task ConfirmQrCheckInAsync_WrongDoctor_ReturnsForbidden()
    {
        DoctorProfile otherDoctor = CreateDoctorProfile(id: 99, userId: 999);
        Appointment appointment = CreateAppointment(id: 100, patientId: 10, doctorId: 20, ClinicToday);
        CheckInToken token = CreateCheckInToken(id: 50, appointment, "HASH_VALID_TOKEN", DayStartUtc, DayEndUtc);

        _doctorProfileRepository.GetByUserIdAsync(999, Arg.Any<CancellationToken>()).Returns(otherDoctor);
        _checkInTokenRepository.GetByTokenHashWithAppointmentAsync("HASH_VALID_TOKEN", Arg.Any<CancellationToken>())
            .Returns(token);

        Result<CheckInResultDto> result = await _sut.ConfirmQrCheckInAsync(
            actorUserId: 999,
            isAdmin: false,
            new QrCheckInRequest("CH1:sample-opaque-token-123456"));

        result.IsFailure.ShouldBeTrue();
        result.Error.Type.ShouldBe(ErrorType.Forbidden);
    }

    [Fact]
    public async Task ConfirmQrCheckInAsync_AdminCanCheckInAnyDoctorAppointmentOnExactDate()
    {
        Appointment appointment = CreateAppointment(id: 100, patientId: 10, doctorId: 20, ClinicToday);
        CheckInToken token = CreateCheckInToken(id: 50, appointment, "HASH_VALID_TOKEN", DayStartUtc, DayEndUtc);

        _checkInTokenRepository.GetByTokenHashWithAppointmentAsync("HASH_VALID_TOKEN", Arg.Any<CancellationToken>())
            .Returns(token);

        Result<CheckInResultDto> result = await _sut.ConfirmQrCheckInAsync(
            actorUserId: 1,
            isAdmin: true,
            new QrCheckInRequest("CH1:sample-opaque-token-123456"));

        result.IsSuccess.ShouldBeTrue();
        result.Value.Status.ShouldBe(AppointmentStatus.CheckedIn);
        token.UsedByStaffId.ShouldBe(1);
    }

    [Fact]
    public async Task SaveAndFinalizeMedicalRecord_CheckedInAppointment_CompletesAppointmentAndLocksRecord()
    {
        DoctorProfile doctorProfile = CreateDoctorProfile(id: 20, userId: 200);
        Appointment appointment = CreateAppointment(id: 100, patientId: 10, doctorId: 20, ClinicToday);
        appointment.CheckIn(FixedUtcNow.AddMinutes(-15));

        _doctorProfileRepository.GetByUserIdAsync(200, Arg.Any<CancellationToken>()).Returns(doctorProfile);
        _appointmentRepository.GetByIdWithDetailsAsync(100, Arg.Any<CancellationToken>()).Returns(appointment);
        _medicalRecordRepository.GetByAppointmentIdWithDetailsAsync(100, Arg.Any<CancellationToken>())
            .Returns((MedicalRecord?)null);

        var request = new SaveMedicalRecordRequest(
            AppointmentId: 100,
            ChiefComplaint: "Headache and fever",
            ClinicalFindings: "Temp 38.2C",
            DiagnosisCode: "j00",
            DiagnosisSummary: "Acute nasopharyngitis",
            TreatmentPlan: "Rest and hydration",
            DoctorNotes: "Follow up if fever persists",
            FollowUpDate: ClinicToday.AddDays(5),
            Prescriptions: [new PrescriptionItemRequest("Paracetamol", "500mg", "3 times daily", 3, "After meal")],
            FinalizeNow: true);

        Result<MedicalRecordDto> result = await _sut.SaveMedicalRecordAsync(doctorUserId: 200, request);

        result.IsSuccess.ShouldBeTrue();
        result.Value.IsFinalized.ShouldBeTrue();
        result.Value.DiagnosisCode.ShouldBe("J00");
        result.Value.Prescriptions.Count.ShouldBe(1);
        appointment.Status.ShouldBe(AppointmentStatus.Completed);
    }

    [Fact]
    public async Task ConfirmPaymentAsync_UnpaidAppointment_MarksPaidAndPreventsDoubleConfirm()
    {
        Appointment appointment = CreateAppointment(id: 100, patientId: 10, doctorId: 20, ClinicToday);
        _appointmentRepository.GetByIdWithDetailsAsync(100, Arg.Any<CancellationToken>()).Returns(appointment);

        Result<PaymentConfirmationDto> first = await _sut.ConfirmPaymentAsync(
            adminUserId: 1,
            appointmentId: 100,
            new ConfirmPaymentRequest("Bank transfer verified"));

        first.IsSuccess.ShouldBeTrue();
        first.Value.PaymentStatus.ShouldBe(PaymentStatus.Paid);
        first.Value.PaidConfirmedByUserId.ShouldBe(1);
        first.Value.PaymentNote.ShouldBe("Bank transfer verified");

        Result<PaymentConfirmationDto> second = await _sut.ConfirmPaymentAsync(
            adminUserId: 1,
            appointmentId: 100,
            new ConfirmPaymentRequest("Duplicate"));

        second.IsFailure.ShouldBeTrue();
        second.Error.Type.ShouldBe(ErrorType.Conflict);
        second.Error.Code.ShouldBe("payment.already_confirmed");
    }

    private static DoctorProfile CreateDoctorProfile(long id, long userId)
    {
        DoctorProfile profile = DoctorProfile.Create(userId, specialtyId: 1, "BS.CKI", 8, "General", FixedUtcNow);
        SetEntityId(profile, id);
        return profile;
    }

    private static Appointment CreateAppointment(long id, long patientId, long doctorId, DateOnly date)
    {
        var startUtc = new DateTimeOffset(date.ToDateTime(new TimeOnly(9, 0)), TimeSpan.FromHours(7)).ToUniversalTime();
        var appointment = Appointment.Create(
            $"APT-{date:yyyyMMdd}-{id:0000}",
            patientId,
            doctorId,
            date,
            startUtc,
            startUtc.AddMinutes(30),
            FixedUtcNow);
        SetEntityId(appointment, id);
        return appointment;
    }

    private static CheckInToken CreateCheckInToken(
        long id,
        Appointment appointment,
        string tokenHash,
        DateTimeOffset validFrom,
        DateTimeOffset expiresAt)
    {
        CheckInToken token = CheckInToken.Create(appointment.Id, tokenHash, validFrom, expiresAt, FixedUtcNow);
        SetEntityId(token, id);
        typeof(CheckInToken).GetProperty(nameof(CheckInToken.Appointment))!
            .SetValue(token, appointment);
        return token;
    }

    private static void SetEntityId(AuditableEntity entity, long id)
    {
        typeof(AuditableEntity)
            .GetProperty(nameof(AuditableEntity.Id), BindingFlags.Public | BindingFlags.Instance)!
            .SetValue(entity, id);
    }
}
