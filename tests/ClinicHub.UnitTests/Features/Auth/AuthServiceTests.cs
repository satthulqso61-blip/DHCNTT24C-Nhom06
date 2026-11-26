using ClinicHub.Application.Common.Interfaces;
using ClinicHub.Application.Features.Auth;
using ClinicHub.Domain.Common;
using ClinicHub.Domain.Entities;
using ClinicHub.Domain.Enums;
using ClinicHub.UnitTests.Common;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Shouldly;
using Xunit;

namespace ClinicHub.UnitTests.Features.Auth;

public sealed class AuthServiceTests
{
    private static readonly DateTimeOffset FixedUtcNow = new(2026, 11, 26, 8, 0, 0, TimeSpan.Zero);

    private readonly IUserRepository _userRepository = Substitute.For<IUserRepository>();
    private readonly IRefreshTokenRepository _refreshTokenRepository = Substitute.For<IRefreshTokenRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IPasswordHasherService _passwordHasher = Substitute.For<IPasswordHasherService>();
    private readonly IJwtTokenService _jwtTokenService = Substitute.For<IJwtTokenService>();
    private readonly FakeTimeProvider _timeProvider = new(FixedUtcNow);
    private readonly AuthService _sut;

    public AuthServiceTests()
    {
        _jwtTokenService.GenerateAccessToken(Arg.Any<User>())
            .Returns(new GeneratedJwtResult("jwt-access-token", FixedUtcNow.AddMinutes(30)));
        _jwtTokenService.GenerateRawRefreshToken().Returns("raw-refresh-token");
        _jwtTokenService.HashRefreshToken("raw-refresh-token").Returns("HASHED_RAW_TOKEN");
        _jwtTokenService.GetRefreshTokenExpiry(Arg.Any<DateTimeOffset>())
            .Returns(call => call.Arg<DateTimeOffset>().AddDays(7));

        _sut = new AuthService(
            _userRepository,
            _refreshTokenRepository,
            _unitOfWork,
            _passwordHasher,
            _jwtTokenService,
            _timeProvider,
            new RegisterRequestValidator(),
            new LoginRequestValidator(),
            NullLogger<AuthService>.Instance);
    }

    [Fact]
    public async Task RegisterAsync_ValidPatient_CreatesUserAndReturnsTokens()
    {
        var request = new RegisterRequest(
            "Nguyen Van A",
            "Patient@ClinicHub.vn",
            "Clinic@123",
            "0901234567",
            "District 1, HCMC",
            Gender.MALE,
            new DateOnly(1998, 5, 14));

        _userRepository.ExistsByEmailAsync("patient@clinichub.vn", Arg.Any<CancellationToken>())
            .Returns(false);
        _passwordHasher.HashPassword(Arg.Any<User>(), "Clinic@123")
            .Returns("HASHED_PASSWORD");

        Result<AuthResponse> result = await _sut.RegisterAsync(request);

        result.IsSuccess.ShouldBeTrue();
        result.Value.AccessToken.ShouldBe("jwt-access-token");
        result.Value.RefreshToken.ShouldBe("raw-refresh-token");
        result.Value.User.Email.ShouldBe("patient@clinichub.vn");
        result.Value.User.Role.ShouldBe(UserRole.PATIENT);
        result.Value.User.Status.ShouldBe(UserStatus.ACTIVE);

        await _userRepository.Received(1).AddAsync(
            Arg.Is<User>(u => u.Email == "patient@clinichub.vn" && u.PasswordHash == "HASHED_PASSWORD"),
            Arg.Any<CancellationToken>());
        await _refreshTokenRepository.Received(1).AddAsync(
            Arg.Is<RefreshToken>(t => t.TokenHash == "HASHED_RAW_TOKEN"),
            Arg.Any<CancellationToken>());
        await _unitOfWork.Received(2).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RegisterAsync_DuplicateEmail_ReturnsConflict()
    {
        var request = new RegisterRequest("Nguyen Van A", "dup@clinichub.vn", "Clinic@123");
        _userRepository.ExistsByEmailAsync("dup@clinichub.vn", Arg.Any<CancellationToken>())
            .Returns(true);

        Result<AuthResponse> result = await _sut.RegisterAsync(request);

        result.IsFailure.ShouldBeTrue();
        result.Error.Type.ShouldBe(ErrorType.Conflict);
        result.Error.Code.ShouldBe("auth.email_already_exists");
    }

    [Fact]
    public async Task RegisterAsync_WeakPasswordAndInvalidEmail_ReturnsValidationError()
    {
        var request = new RegisterRequest("", "not-an-email", "weak");

        Result<AuthResponse> result = await _sut.RegisterAsync(request);

        result.IsFailure.ShouldBeTrue();
        result.Error.Type.ShouldBe(ErrorType.Validation);
        result.Error.Code.ShouldBe("validation.failed");
        result.Error.Extensions.ShouldNotBeNull();
        result.Error.Extensions.ContainsKey("errors").ShouldBeTrue();
    }

    [Fact]
    public async Task LoginAsync_ActiveUserWithValidCredentials_ReturnsTokens()
    {
        User user = User.Create("Patient A", "patient@clinichub.vn", "HASH", UserRole.PATIENT, FixedUtcNow);
        _userRepository.GetByEmailAsync("patient@clinichub.vn", Arg.Any<CancellationToken>())
            .Returns(user);
        _passwordHasher.VerifyPassword(user, "HASH", "Clinic@123").Returns(true);

        Result<AuthResponse> result = await _sut.LoginAsync(new LoginRequest("PATIENT@clinichub.vn", "Clinic@123"));

        result.IsSuccess.ShouldBeTrue();
        result.Value.AccessToken.ShouldBe("jwt-access-token");
        result.Value.RefreshToken.ShouldBe("raw-refresh-token");
        await _refreshTokenRepository.Received(1).AddAsync(Arg.Any<RefreshToken>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task LoginAsync_WrongPassword_ReturnsUnauthorized()
    {
        User user = User.Create("Patient A", "patient@clinichub.vn", "HASH", UserRole.PATIENT, FixedUtcNow);
        _userRepository.GetByEmailAsync("patient@clinichub.vn", Arg.Any<CancellationToken>())
            .Returns(user);
        _passwordHasher.VerifyPassword(user, "HASH", "Wrong@123").Returns(false);

        Result<AuthResponse> result = await _sut.LoginAsync(new LoginRequest("patient@clinichub.vn", "Wrong@123"));

        result.IsFailure.ShouldBeTrue();
        result.Error.Type.ShouldBe(ErrorType.Unauthorized);
        result.Error.Code.ShouldBe("auth.invalid_credentials");
    }

    [Fact]
    public async Task LoginAsync_LockedAccount_ReturnsForbidden()
    {
        User user = User.Create("Locked User", "locked@clinichub.vn", "HASH", UserRole.PATIENT, FixedUtcNow);
        user.SetStatus(UserStatus.LOCKED, unlockBooking: false, FixedUtcNow);

        _userRepository.GetByEmailAsync("locked@clinichub.vn", Arg.Any<CancellationToken>())
            .Returns(user);
        _passwordHasher.VerifyPassword(user, "HASH", "Clinic@123").Returns(true);

        Result<AuthResponse> result = await _sut.LoginAsync(new LoginRequest("locked@clinichub.vn", "Clinic@123"));

        result.IsFailure.ShouldBeTrue();
        result.Error.Type.ShouldBe(ErrorType.Forbidden);
        result.Error.Code.ShouldBe("auth.account_locked");
    }

    [Fact]
    public async Task LoginAsync_InvalidInput_ReturnsValidationError()
    {
        Result<AuthResponse> result = await _sut.LoginAsync(new LoginRequest("bad", ""));

        result.IsFailure.ShouldBeTrue();
        result.Error.Type.ShouldBe(ErrorType.Validation);
    }

    [Fact]
    public async Task RefreshAsync_ValidToken_RotatesTokenAndReturnsNewPair()
    {
        var familyId = Guid.NewGuid();
        User user = User.Create("Patient A", "patient@clinichub.vn", "HASH", UserRole.PATIENT, FixedUtcNow);
        RefreshToken existing = RefreshToken.Create(1, "OLD_HASH", familyId, FixedUtcNow.AddDays(5), FixedUtcNow);

        _jwtTokenService.HashRefreshToken("old-raw").Returns("OLD_HASH");
        _jwtTokenService.GenerateRawRefreshToken().Returns("new-raw");
        _jwtTokenService.HashRefreshToken("new-raw").Returns("NEW_HASH");
        _refreshTokenRepository.GetByTokenHashAsync("OLD_HASH", Arg.Any<CancellationToken>()).Returns(existing);
        _userRepository.GetByIdWithDoctorProfileAsync(1, Arg.Any<CancellationToken>()).Returns(user);

        Result<AuthResponse> result = await _sut.RefreshAsync("old-raw");

        result.IsSuccess.ShouldBeTrue();
        result.Value.RefreshToken.ShouldBe("new-raw");
        existing.IsRevoked.ShouldBeTrue();
        existing.ReplacedByTokenHash.ShouldBe("NEW_HASH");
        await _refreshTokenRepository.Received(1).AddAsync(
            Arg.Is<RefreshToken>(t => t.TokenHash == "NEW_HASH" && t.TokenFamilyId == familyId),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RefreshAsync_MissingOrUnknownToken_ReturnsUnauthorized()
    {
        Result<AuthResponse> missingResult = await _sut.RefreshAsync("  ");
        missingResult.IsFailure.ShouldBeTrue();
        missingResult.Error.Code.ShouldBe("auth.refresh_token_missing");

        _jwtTokenService.HashRefreshToken("unknown").Returns("UNKNOWN_HASH");
        _refreshTokenRepository.GetByTokenHashAsync("UNKNOWN_HASH", Arg.Any<CancellationToken>())
            .Returns((RefreshToken?)null);

        Result<AuthResponse> invalidResult = await _sut.RefreshAsync("unknown");
        invalidResult.IsFailure.ShouldBeTrue();
        invalidResult.Error.Code.ShouldBe("auth.refresh_token_invalid");
    }

    [Fact]
    public async Task RefreshAsync_ReusedRevokedToken_RevokesWholeFamilyAndReturnsUnauthorized()
    {
        var familyId = Guid.NewGuid();
        RefreshToken reused = RefreshToken.Create(1, "REUSED_HASH", familyId, FixedUtcNow.AddDays(5), FixedUtcNow);
        reused.Revoke(FixedUtcNow.AddMinutes(-5), "NEXT_HASH");

        _jwtTokenService.HashRefreshToken("reused-raw").Returns("REUSED_HASH");
        _refreshTokenRepository.GetByTokenHashAsync("REUSED_HASH", Arg.Any<CancellationToken>()).Returns(reused);

        Result<AuthResponse> result = await _sut.RefreshAsync("reused-raw");

        result.IsFailure.ShouldBeTrue();
        result.Error.Type.ShouldBe(ErrorType.Unauthorized);
        result.Error.Code.ShouldBe("auth.refresh_token_reused");
        await _refreshTokenRepository.Received(1).RevokeFamilyAsync(familyId, FixedUtcNow, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RefreshAsync_ExpiredToken_ReturnsUnauthorized()
    {
        RefreshToken expired = RefreshToken.Create(1, "EXP_HASH", Guid.NewGuid(), FixedUtcNow.AddMinutes(-1), FixedUtcNow.AddDays(-7));
        _jwtTokenService.HashRefreshToken("exp-raw").Returns("EXP_HASH");
        _refreshTokenRepository.GetByTokenHashAsync("EXP_HASH", Arg.Any<CancellationToken>()).Returns(expired);

        Result<AuthResponse> result = await _sut.RefreshAsync("exp-raw");

        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("auth.refresh_token_expired");
    }

    [Fact]
    public async Task RefreshAsync_LockedUser_RevokesAllUserTokensAndReturnsForbidden()
    {
        User user = User.Create("Locked User", "locked@clinichub.vn", "HASH", UserRole.PATIENT, FixedUtcNow);
        user.SetStatus(UserStatus.LOCKED, false, FixedUtcNow);
        RefreshToken token = RefreshToken.Create(1, "VALID_HASH", Guid.NewGuid(), FixedUtcNow.AddDays(5), FixedUtcNow);

        _jwtTokenService.HashRefreshToken("valid-raw").Returns("VALID_HASH");
        _refreshTokenRepository.GetByTokenHashAsync("VALID_HASH", Arg.Any<CancellationToken>()).Returns(token);
        _userRepository.GetByIdWithDoctorProfileAsync(1, Arg.Any<CancellationToken>()).Returns(user);

        Result<AuthResponse> result = await _sut.RefreshAsync("valid-raw");

        result.IsFailure.ShouldBeTrue();
        result.Error.Type.ShouldBe(ErrorType.Forbidden);
        result.Error.Code.ShouldBe("auth.account_locked");
        await _refreshTokenRepository.Received(1).RevokeAllForUserAsync(user.Id, FixedUtcNow, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task LogoutAsync_WithSpecificToken_RevokesOnlyThatToken()
    {
        RefreshToken token = RefreshToken.Create(10, "TOKEN_HASH", Guid.NewGuid(), FixedUtcNow.AddDays(5), FixedUtcNow);
        _jwtTokenService.HashRefreshToken("token-raw").Returns("TOKEN_HASH");
        _refreshTokenRepository.GetByTokenHashAsync("TOKEN_HASH", Arg.Any<CancellationToken>()).Returns(token);

        Result result = await _sut.LogoutAsync(10, "token-raw");

        result.IsSuccess.ShouldBeTrue();
        token.IsRevoked.ShouldBeTrue();
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task LogoutAsync_WithoutToken_RevokesAllTokensForUser()
    {
        Result result = await _sut.LogoutAsync(10, null);

        result.IsSuccess.ShouldBeTrue();
        await _refreshTokenRepository.Received(1).RevokeAllForUserAsync(10, FixedUtcNow, Arg.Any<CancellationToken>());
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
