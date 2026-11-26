using ClinicHub.Application.Common.Interfaces;
using ClinicHub.Application.Common.Validation;
using ClinicHub.Application.Features.Users;
using ClinicHub.Domain.Common;
using ClinicHub.Domain.Entities;
using ClinicHub.Domain.Enums;
using FluentValidation;
using Microsoft.Extensions.Logging;

namespace ClinicHub.Application.Features.Auth;

public sealed class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPasswordHasherService _passwordHasher;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly TimeProvider _timeProvider;
    private readonly IValidator<RegisterRequest> _registerValidator;
    private readonly IValidator<LoginRequest> _loginValidator;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        IUserRepository userRepository,
        IRefreshTokenRepository refreshTokenRepository,
        IUnitOfWork unitOfWork,
        IPasswordHasherService passwordHasher,
        IJwtTokenService jwtTokenService,
        TimeProvider timeProvider,
        IValidator<RegisterRequest> registerValidator,
        IValidator<LoginRequest> loginValidator,
        ILogger<AuthService> logger)
    {
        _userRepository = userRepository;
        _refreshTokenRepository = refreshTokenRepository;
        _unitOfWork = unitOfWork;
        _passwordHasher = passwordHasher;
        _jwtTokenService = jwtTokenService;
        _timeProvider = timeProvider;
        _registerValidator = registerValidator;
        _loginValidator = loginValidator;
        _logger = logger;
    }

    public async Task<Result<AuthResponse>> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken = default)
    {
        Error? validationError = await ValidationHelper.ValidateAsync(_registerValidator, request, cancellationToken);
        if (validationError is not null)
        {
            return validationError;
        }

        string normalizedEmail = request.Email.Trim().ToLowerInvariant();
        if (await _userRepository.ExistsByEmailAsync(normalizedEmail, cancellationToken))
        {
            return Error.Conflict("auth.email_already_exists", "An account with this email already exists.");
        }

        DateTimeOffset utcNow = _timeProvider.GetUtcNow();
        User patient = User.Create(
            request.FullName,
            normalizedEmail,
            "PENDING_HASH",
            UserRole.PATIENT,
            utcNow,
            request.Phone,
            avatarUrl: null,
            request.Address,
            request.Gender,
            request.DateOfBirth);

        string passwordHash = _passwordHasher.HashPassword(patient, request.Password);
        patient.ChangePassword(passwordHash, utcNow);

        await _userRepository.AddAsync(patient, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        AuthResponse response = await IssueTokenPairAsync(patient, Guid.NewGuid(), utcNow, cancellationToken);
        _logger.LogInformation("Registered new PATIENT user {UserId}.", patient.Id);
        return response;
    }

    public async Task<Result<AuthResponse>> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default)
    {
        Error? validationError = await ValidationHelper.ValidateAsync(_loginValidator, request, cancellationToken);
        if (validationError is not null)
        {
            return validationError;
        }

        string normalizedEmail = request.Email.Trim().ToLowerInvariant();
        User? user = await _userRepository.GetByEmailAsync(normalizedEmail, cancellationToken);
        if (user is null || !_passwordHasher.VerifyPassword(user, user.PasswordHash, request.Password))
        {
            return Error.Unauthorized("auth.invalid_credentials", "Invalid email or password.");
        }

        if (user.Status == UserStatus.LOCKED)
        {
            _logger.LogWarning("Blocked login attempt for locked user {UserId}.", user.Id);
            return Error.Forbidden("auth.account_locked", "Your account has been locked by an administrator.");
        }

        DateTimeOffset utcNow = _timeProvider.GetUtcNow();
        AuthResponse response = await IssueTokenPairAsync(user, Guid.NewGuid(), utcNow, cancellationToken);

        _logger.LogInformation("User {UserId} with role {Role} logged in.", user.Id, user.Role);
        return response;
    }

    public async Task<Result<AuthResponse>> RefreshAsync(
        string? rawRefreshToken,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(rawRefreshToken))
        {
            return Error.Unauthorized("auth.refresh_token_missing", "Refresh token is required.");
        }

        DateTimeOffset utcNow = _timeProvider.GetUtcNow();
        string tokenHash = _jwtTokenService.HashRefreshToken(rawRefreshToken);
        RefreshToken? existingToken = await _refreshTokenRepository.GetByTokenHashAsync(tokenHash, cancellationToken);

        if (existingToken is null)
        {
            return Error.Unauthorized("auth.refresh_token_invalid", "Refresh token is invalid.");
        }

        if (existingToken.IsRevoked)
        {
            await _refreshTokenRepository.RevokeFamilyAsync(existingToken.TokenFamilyId, utcNow, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            _logger.LogWarning(
                "Detected refresh token reuse for user {UserId} and token family {TokenFamilyId}. Family revoked.",
                existingToken.UserId,
                existingToken.TokenFamilyId);
            return Error.Unauthorized("auth.refresh_token_reused", "Refresh token has already been used or revoked.");
        }

        if (existingToken.IsExpired(utcNow))
        {
            return Error.Unauthorized("auth.refresh_token_expired", "Refresh token has expired.");
        }

        User? user = await _userRepository.GetByIdWithDoctorProfileAsync(existingToken.UserId, cancellationToken);
        if (user is null)
        {
            return Error.Unauthorized("auth.user_not_found", "User account no longer exists.");
        }

        if (user.Status == UserStatus.LOCKED)
        {
            await _refreshTokenRepository.RevokeAllForUserAsync(user.Id, utcNow, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return Error.Forbidden("auth.account_locked", "Your account has been locked by an administrator.");
        }

        string newRawRefreshToken = _jwtTokenService.GenerateRawRefreshToken();
        string newRefreshTokenHash = _jwtTokenService.HashRefreshToken(newRawRefreshToken);

        existingToken.Revoke(utcNow, newRefreshTokenHash);

        RefreshToken replacement = RefreshToken.Create(
            user.Id,
            newRefreshTokenHash,
            existingToken.TokenFamilyId,
            _jwtTokenService.GetRefreshTokenExpiry(utcNow),
            utcNow);

        await _refreshTokenRepository.AddAsync(replacement, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        GeneratedJwtResult jwt = _jwtTokenService.GenerateAccessToken(user);
        return new AuthResponse(jwt.AccessToken, jwt.ExpiresAtUtc, newRawRefreshToken, user.ToProfileDto(utcNow));
    }

    public async Task<Result> LogoutAsync(
        long userId,
        string? rawRefreshToken,
        CancellationToken cancellationToken = default)
    {
        DateTimeOffset utcNow = _timeProvider.GetUtcNow();

        if (!string.IsNullOrWhiteSpace(rawRefreshToken))
        {
            string tokenHash = _jwtTokenService.HashRefreshToken(rawRefreshToken);
            RefreshToken? token = await _refreshTokenRepository.GetByTokenHashAsync(tokenHash, cancellationToken);
            if (token is not null && token.UserId == userId && !token.IsRevoked)
            {
                token.Revoke(utcNow);
            }
        }
        else
        {
            await _refreshTokenRepository.RevokeAllForUserAsync(userId, utcNow, cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("User {UserId} logged out.", userId);
        return Result.Success();
    }

    private async Task<AuthResponse> IssueTokenPairAsync(
        User user,
        Guid tokenFamilyId,
        DateTimeOffset utcNow,
        CancellationToken cancellationToken)
    {
        GeneratedJwtResult jwt = _jwtTokenService.GenerateAccessToken(user);
        string rawRefreshToken = _jwtTokenService.GenerateRawRefreshToken();
        string refreshTokenHash = _jwtTokenService.HashRefreshToken(rawRefreshToken);

        RefreshToken refreshToken = RefreshToken.Create(
            user.Id,
            refreshTokenHash,
            tokenFamilyId,
            _jwtTokenService.GetRefreshTokenExpiry(utcNow),
            utcNow);

        await _refreshTokenRepository.AddAsync(refreshToken, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new AuthResponse(jwt.AccessToken, jwt.ExpiresAtUtc, rawRefreshToken, user.ToProfileDto(utcNow));
    }
}
