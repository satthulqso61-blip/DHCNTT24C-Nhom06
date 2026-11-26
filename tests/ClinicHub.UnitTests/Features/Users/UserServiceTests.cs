using ClinicHub.Application.Common.Interfaces;
using ClinicHub.Application.Common.Models;
using ClinicHub.Application.Common.Options;
using ClinicHub.Application.Features.Users;
using ClinicHub.Domain.Common;
using ClinicHub.Domain.Entities;
using ClinicHub.Domain.Enums;
using ClinicHub.UnitTests.Common;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;
using Shouldly;
using Xunit;

namespace ClinicHub.UnitTests.Features.Users;

public sealed class UserServiceTests
{
    private static readonly DateTimeOffset FixedUtcNow = new(2026, 11, 26, 8, 0, 0, TimeSpan.Zero);

    private readonly IUserRepository _userRepository = Substitute.For<IUserRepository>();
    private readonly IDoctorProfileRepository _doctorProfileRepository = Substitute.For<IDoctorProfileRepository>();
    private readonly IRefreshTokenRepository _refreshTokenRepository = Substitute.For<IRefreshTokenRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IPasswordHasherService _passwordHasher = Substitute.For<IPasswordHasherService>();
    private readonly FakeTimeProvider _timeProvider = new(FixedUtcNow);
    private readonly UserService _sut;

    public UserServiceTests()
    {
        _unitOfWork.ExecuteInTransactionAsync(Arg.Any<Func<CancellationToken, Task>>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<Func<CancellationToken, Task>>()(call.Arg<CancellationToken>()));

        _sut = new UserService(
            _userRepository,
            _doctorProfileRepository,
            _refreshTokenRepository,
            _unitOfWork,
            _passwordHasher,
            _timeProvider,
            Options.Create(new BookingPolicyOptions()),
            new UpdateMyProfileRequestValidator(),
            new ChangePasswordRequestValidator(),
            new CreateDoctorRequestValidator(),
            NullLogger<UserService>.Instance);
    }

    [Fact]
    public async Task GetCurrentUserProfileAsync_UserExistsWithDoctorProfile_ReturnsProfile()
    {
        User doctor = User.Create("Dr. Binh", "doctor@clinichub.vn", "HASH", UserRole.DOCTOR, FixedUtcNow);
        DoctorProfile profile = DoctorProfile.Create(1, 2, "BS.CKI", 12, "Internal Medicine", FixedUtcNow);
        doctor.AttachDoctorProfile(profile);

        _userRepository.GetByIdWithDoctorProfileAsync(1, Arg.Any<CancellationToken>()).Returns(doctor);

        Result<UserProfileDto> result = await _sut.GetCurrentUserProfileAsync(1);

        result.IsSuccess.ShouldBeTrue();
        result.Value.Email.ShouldBe("doctor@clinichub.vn");
        result.Value.DoctorProfile.ShouldNotBeNull();
        result.Value.DoctorProfile.Degree.ShouldBe("BS.CKI");
        result.Value.DoctorProfile.ExperienceYears.ShouldBe(12);
    }

    [Fact]
    public async Task GetCurrentUserProfileAsync_UserMissing_ReturnsNotFound()
    {
        _userRepository.GetByIdWithDoctorProfileAsync(999, Arg.Any<CancellationToken>()).Returns((User?)null);

        Result<UserProfileDto> result = await _sut.GetCurrentUserProfileAsync(999);

        result.IsFailure.ShouldBeTrue();
        result.Error.Type.ShouldBe(ErrorType.NotFound);
    }

    [Fact]
    public async Task UpdateCurrentUserProfileAsync_ValidRequest_UpdatesFieldsAndSaves()
    {
        User user = User.Create("Old Name", "patient@clinichub.vn", "HASH", UserRole.PATIENT, FixedUtcNow);
        _userRepository.GetByIdWithDoctorProfileAsync(1, Arg.Any<CancellationToken>()).Returns(user);

        var request = new UpdateMyProfileRequest(
            "New Name",
            "0909123456",
            "https://cdn.clinichub.vn/avatar.png",
            "123 Nguyen Hue, HCMC",
            Gender.FEMALE,
            new DateOnly(1999, 1, 20));

        Result<UserProfileDto> result = await _sut.UpdateCurrentUserProfileAsync(1, request);

        result.IsSuccess.ShouldBeTrue();
        result.Value.FullName.ShouldBe("New Name");
        result.Value.Phone.ShouldBe("0909123456");
        result.Value.AvatarUrl.ShouldBe("https://cdn.clinichub.vn/avatar.png");
        result.Value.Gender.ShouldBe(Gender.FEMALE);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateCurrentUserProfileAsync_InvalidAvatarUrl_ReturnsValidationError()
    {
        var request = new UpdateMyProfileRequest("Valid Name", null, "not-a-url", null, null, null);

        Result<UserProfileDto> result = await _sut.UpdateCurrentUserProfileAsync(1, request);

        result.IsFailure.ShouldBeTrue();
        result.Error.Type.ShouldBe(ErrorType.Validation);
    }

    [Fact]
    public async Task ChangePasswordAsync_ValidCurrentPassword_ChangesHashAndRevokesTokens()
    {
        User user = User.Create("Patient", "patient@clinichub.vn", "OLD_HASH", UserRole.PATIENT, FixedUtcNow);
        _userRepository.GetByIdAsync(1, Arg.Any<CancellationToken>()).Returns(user);
        _passwordHasher.VerifyPassword(user, "OLD_HASH", "Clinic@123").Returns(true);
        _passwordHasher.HashPassword(user, "NewClinic@456").Returns("NEW_HASH");

        Result result = await _sut.ChangePasswordAsync(1, new ChangePasswordRequest("Clinic@123", "NewClinic@456"));

        result.IsSuccess.ShouldBeTrue();
        user.PasswordHash.ShouldBe("NEW_HASH");
        await _refreshTokenRepository.Received(1).RevokeAllForUserAsync(user.Id, FixedUtcNow, Arg.Any<CancellationToken>());
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ChangePasswordAsync_WrongCurrentPassword_ReturnsValidationError()
    {
        User user = User.Create("Patient", "patient@clinichub.vn", "OLD_HASH", UserRole.PATIENT, FixedUtcNow);
        _userRepository.GetByIdAsync(1, Arg.Any<CancellationToken>()).Returns(user);
        _passwordHasher.VerifyPassword(user, "OLD_HASH", "Wrong@123").Returns(false);

        Result result = await _sut.ChangePasswordAsync(1, new ChangePasswordRequest("Wrong@123", "NewClinic@456"));

        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("user.invalid_current_password");
    }

    [Fact]
    public async Task CreateDoctorAsync_ValidRequest_CreatesUserAndProfileInsideTransaction()
    {
        var request = new CreateDoctorRequest(
            "Dr. Le Minh Chau",
            "chau.doctor@clinichub.vn",
            "Clinic@123",
            "0902223334",
            "District 3, HCMC",
            Gender.FEMALE,
            new DateOnly(1988, 3, 12),
            SpecialtyId: 3,
            Degree: "ThS.BS",
            ExperienceYears: 8,
            Bio: "ENT specialist");

        _userRepository.ExistsByEmailAsync("chau.doctor@clinichub.vn", Arg.Any<CancellationToken>())
            .Returns(false);
        _passwordHasher.HashPassword(Arg.Any<User>(), "Clinic@123").Returns("DOCTOR_HASH");

        Result<UserProfileDto> result = await _sut.CreateDoctorAsync(request);

        result.IsSuccess.ShouldBeTrue();
        result.Value.Role.ShouldBe(UserRole.DOCTOR);
        result.Value.DoctorProfile.ShouldNotBeNull();
        result.Value.DoctorProfile.SpecialtyId.ShouldBe(3);
        result.Value.DoctorProfile.Degree.ShouldBe("ThS.BS");

        await _unitOfWork.Received(1).ExecuteInTransactionAsync(
            Arg.Any<Func<CancellationToken, Task>>(),
            Arg.Any<CancellationToken>());
        await _userRepository.Received(1).AddAsync(
            Arg.Is<User>(u => u.Role == UserRole.DOCTOR && u.Email == "chau.doctor@clinichub.vn"),
            Arg.Any<CancellationToken>());
        await _doctorProfileRepository.Received(1).AddAsync(
            Arg.Is<DoctorProfile>(p => p.SpecialtyId == 3 && p.Degree == "ThS.BS"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateDoctorAsync_DuplicateEmail_ReturnsConflict()
    {
        var request = new CreateDoctorRequest(
            "Dr. Le", "dup@clinichub.vn", "Clinic@123", null, null, null, null, 1, "BS", 5, null);
        _userRepository.ExistsByEmailAsync("dup@clinichub.vn", Arg.Any<CancellationToken>()).Returns(true);

        Result<UserProfileDto> result = await _sut.CreateDoctorAsync(request);

        result.IsFailure.ShouldBeTrue();
        result.Error.Type.ShouldBe(ErrorType.Conflict);
    }

    [Fact]
    public async Task GetUsersAsync_NormalizesPagingBoundsAndMapsResults()
    {
        User u1 = User.Create("User 1", "u1@clinichub.vn", "H", UserRole.PATIENT, FixedUtcNow);
        _userRepository.GetPagedAsync(1, 100, UserRole.PATIENT, null, "u1", Arg.Any<CancellationToken>())
            .Returns((new List<User> { u1 }, 1));

        Result<PagedResult<AdminUserSummaryDto>> result = await _sut.GetUsersAsync(
            new GetUsersQuery(Page: -2, PageSize: 500, Role: UserRole.PATIENT, Status: null, Search: "u1"));

        result.IsSuccess.ShouldBeTrue();
        result.Value.Page.ShouldBe(1);
        result.Value.PageSize.ShouldBe(100);
        result.Value.TotalCount.ShouldBe(1);
        result.Value.Items.Count.ShouldBe(1);
    }

    [Fact]
    public async Task UpdateUserStatusAsync_LockTargetUser_LocksAndRevokesRefreshTokens()
    {
        User target = User.Create("Patient", "p@clinichub.vn", "H", UserRole.PATIENT, FixedUtcNow);
        _userRepository.GetByIdAsync(2, Arg.Any<CancellationToken>()).Returns(target);

        Result<AdminUserSummaryDto> result = await _sut.UpdateUserStatusAsync(
            targetUserId: 2,
            actorUserId: 1,
            new UpdateUserStatusRequest(UserStatus.LOCKED, UnlockBooking: false));

        result.IsSuccess.ShouldBeTrue();
        result.Value.Status.ShouldBe(UserStatus.LOCKED);
        await _refreshTokenRepository.Received(1).RevokeAllForUserAsync(target.Id, FixedUtcNow, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateUserStatusAsync_AdminLockingSelf_ReturnsValidationError()
    {
        Result<AdminUserSummaryDto> result = await _sut.UpdateUserStatusAsync(
            targetUserId: 1,
            actorUserId: 1,
            new UpdateUserStatusRequest(UserStatus.LOCKED));

        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("user.cannot_lock_self");
    }

    [Fact]
    public async Task UpdateUserStatusAsync_ActivateWithUnlockBooking_ResetsLateCancelAndBookingLock()
    {
        User target = User.Create("Patient", "p@clinichub.vn", "H", UserRole.PATIENT, FixedUtcNow);
        target.IncrementLateCancelCount(FixedUtcNow);
        target.IncrementLateCancelCount(FixedUtcNow);
        target.IncrementLateCancelCount(FixedUtcNow);
        target.SetStatus(UserStatus.LOCKED, false, FixedUtcNow);

        _userRepository.GetByIdAsync(2, Arg.Any<CancellationToken>()).Returns(target);

        Result<AdminUserSummaryDto> result = await _sut.UpdateUserStatusAsync(
            2,
            1,
            new UpdateUserStatusRequest(UserStatus.ACTIVE, UnlockBooking: true));

        result.IsSuccess.ShouldBeTrue();
        result.Value.Status.ShouldBe(UserStatus.ACTIVE);
        result.Value.LateCancelCount.ShouldBe(0);
        result.Value.BookingLockedUntil.ShouldBeNull();
        result.Value.IsBookingLocked.ShouldBeFalse();
    }

    [Fact]
    public async Task IncrementLateCancelCountAsync_ReachesThreshold3_LocksBookingFor7Days()
    {
        User patient = User.Create("Patient", "p@clinichub.vn", "H", UserRole.PATIENT, FixedUtcNow);
        _userRepository.GetByIdAsync(5, Arg.Any<CancellationToken>()).Returns(patient);

        Result<LateCancelPenaltyDto> first = await _sut.IncrementLateCancelCountAsync(5);
        first.IsSuccess.ShouldBeTrue();
        first.Value.LateCancelCount.ShouldBe(1);
        first.Value.IsBookingLocked.ShouldBeFalse();
        first.Value.BookingLockedUntil.ShouldBeNull();

        _timeProvider.Advance(TimeSpan.FromDays(2));
        Result<LateCancelPenaltyDto> second = await _sut.IncrementLateCancelCountAsync(5);
        second.IsSuccess.ShouldBeTrue();
        second.Value.LateCancelCount.ShouldBe(2);
        second.Value.IsBookingLocked.ShouldBeFalse();

        _timeProvider.Advance(TimeSpan.FromDays(1));
        DateTimeOffset thirdTime = _timeProvider.GetUtcNow();
        Result<LateCancelPenaltyDto> third = await _sut.IncrementLateCancelCountAsync(5);

        third.IsSuccess.ShouldBeTrue();
        third.Value.LateCancelCount.ShouldBe(3);
        third.Value.IsBookingLocked.ShouldBeTrue();
        third.Value.BookingLockedUntil.ShouldBe(thirdTime.AddDays(7));
    }

    [Fact]
    public async Task IncrementLateCancelCountAsync_After30DaysRollingWindow_ResetsCounterTo1()
    {
        User patient = User.Create("Patient", "p@clinichub.vn", "H", UserRole.PATIENT, FixedUtcNow);
        patient.IncrementLateCancelCount(FixedUtcNow);
        patient.IncrementLateCancelCount(FixedUtcNow.AddDays(1));
        _userRepository.GetByIdAsync(5, Arg.Any<CancellationToken>()).Returns(patient);

        _timeProvider.SetUtcNow(FixedUtcNow.AddDays(32));
        Result<LateCancelPenaltyDto> result = await _sut.IncrementLateCancelCountAsync(5);

        result.IsSuccess.ShouldBeTrue();
        result.Value.LateCancelCount.ShouldBe(1);
        result.Value.IsBookingLocked.ShouldBeFalse();
    }

    [Fact]
    public async Task GetMyDoctorProfileAsync_And_GetMyBookingStatusAsync_ReturnExpectedResults()
    {
        DoctorProfile profile = DoctorProfile.Create(10, 4, "PGS.TS", 20, "Cardiology", FixedUtcNow);
        _doctorProfileRepository.GetByUserIdAsync(10, Arg.Any<CancellationToken>()).Returns(profile);

        Result<DoctorProfileDto> docResult = await _sut.GetMyDoctorProfileAsync(10);
        docResult.IsSuccess.ShouldBeTrue();
        docResult.Value.Degree.ShouldBe("PGS.TS");

        User patient = User.Create("Patient", "p@clinichub.vn", "H", UserRole.PATIENT, FixedUtcNow);
        _userRepository.GetByIdAsync(11, Arg.Any<CancellationToken>()).Returns(patient);

        Result<LateCancelPenaltyDto> bookingStatus = await _sut.GetMyBookingStatusAsync(11);
        bookingStatus.IsSuccess.ShouldBeTrue();
        bookingStatus.Value.IsBookingLocked.ShouldBeFalse();
    }
}
