using ClinicHub.Application.Common.Interfaces;
using ClinicHub.Application.Common.Models;
using ClinicHub.Application.Common.Options;
using ClinicHub.Application.Common.Validation;
using ClinicHub.Domain.Common;
using ClinicHub.Domain.Entities;
using ClinicHub.Domain.Enums;
using FluentValidation;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ClinicHub.Application.Features.Users;

public sealed class UserService : IUserService
{
    private const int MaxPageSize = 100;

    private readonly IUserRepository _userRepository;
    private readonly IDoctorProfileRepository _doctorProfileRepository;
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPasswordHasherService _passwordHasher;
    private readonly TimeProvider _timeProvider;
    private readonly BookingPolicyOptions _bookingPolicy;
    private readonly IValidator<UpdateMyProfileRequest> _updateProfileValidator;
    private readonly IValidator<ChangePasswordRequest> _changePasswordValidator;
    private readonly IValidator<CreateDoctorRequest> _createDoctorValidator;
    private readonly ILogger<UserService> _logger;

    public UserService(
        IUserRepository userRepository,
        IDoctorProfileRepository doctorProfileRepository,
        IRefreshTokenRepository refreshTokenRepository,
        IUnitOfWork unitOfWork,
        IPasswordHasherService passwordHasher,
        TimeProvider timeProvider,
        IOptions<BookingPolicyOptions> bookingPolicyOptions,
        IValidator<UpdateMyProfileRequest> updateProfileValidator,
        IValidator<ChangePasswordRequest> changePasswordValidator,
        IValidator<CreateDoctorRequest> createDoctorValidator,
        ILogger<UserService> logger)
    {
        _userRepository = userRepository;
        _doctorProfileRepository = doctorProfileRepository;
        _refreshTokenRepository = refreshTokenRepository;
        _unitOfWork = unitOfWork;
        _passwordHasher = passwordHasher;
        _timeProvider = timeProvider;
        _bookingPolicy = bookingPolicyOptions.Value;
        _updateProfileValidator = updateProfileValidator;
        _changePasswordValidator = changePasswordValidator;
        _createDoctorValidator = createDoctorValidator;
        _logger = logger;
    }

    public async Task<Result<UserProfileDto>> GetCurrentUserProfileAsync(
        long userId,
        CancellationToken cancellationToken = default)
    {
        User? user = await _userRepository.GetByIdWithDoctorProfileAsync(userId, cancellationToken);
        if (user is null)
        {
            return Error.NotFound("user.not_found", "User was not found.");
        }

        return user.ToProfileDto(_timeProvider.GetUtcNow());
    }

    public async Task<Result<UserProfileDto>> UpdateCurrentUserProfileAsync(
        long userId,
        UpdateMyProfileRequest request,
        CancellationToken cancellationToken = default)
    {
        Error? validationError = await ValidationHelper.ValidateAsync(_updateProfileValidator, request, cancellationToken);
        if (validationError is not null)
        {
            return validationError;
        }

        User? user = await _userRepository.GetByIdWithDoctorProfileAsync(userId, cancellationToken);
        if (user is null)
        {
            return Error.NotFound("user.not_found", "User was not found.");
        }

        DateTimeOffset utcNow = _timeProvider.GetUtcNow();
        user.UpdateProfile(
            request.FullName,
            request.Phone,
            request.AvatarUrl,
            request.Address,
            request.Gender,
            request.DateOfBirth,
            utcNow);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return user.ToProfileDto(utcNow);
    }

    public async Task<Result> ChangePasswordAsync(
        long userId,
        ChangePasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        Error? validationError = await ValidationHelper.ValidateAsync(_changePasswordValidator, request, cancellationToken);
        if (validationError is not null)
        {
            return Result.Failure(validationError);
        }

        User? user = await _userRepository.GetByIdAsync(userId, cancellationToken);
        if (user is null)
        {
            return Result.Failure(Error.NotFound("user.not_found", "User was not found."));
        }

        if (!_passwordHasher.VerifyPassword(user, user.PasswordHash, request.CurrentPassword))
        {
            return Result.Failure(Error.Validation("user.invalid_current_password", "Current password is incorrect."));
        }

        DateTimeOffset utcNow = _timeProvider.GetUtcNow();
        string newHash = _passwordHasher.HashPassword(user, request.NewPassword);
        user.ChangePassword(newHash, utcNow);

        await _refreshTokenRepository.RevokeAllForUserAsync(user.Id, utcNow, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("User {UserId} changed password and revoked active refresh tokens.", user.Id);
        return Result.Success();
    }

    public async Task<Result<DoctorProfileDto>> GetMyDoctorProfileAsync(
        long userId,
        CancellationToken cancellationToken = default)
    {
        DoctorProfile? profile = await _doctorProfileRepository.GetByUserIdAsync(userId, cancellationToken);
        if (profile is null)
        {
            return Error.NotFound("doctor_profile.not_found", "Doctor profile was not found.");
        }

        return new DoctorProfileDto(
            profile.Id,
            profile.UserId,
            profile.SpecialtyId,
            profile.Degree,
            profile.ExperienceYears,
            profile.Bio);
    }

    public async Task<Result<LateCancelPenaltyDto>> GetMyBookingStatusAsync(
        long userId,
        CancellationToken cancellationToken = default)
    {
        User? user = await _userRepository.GetByIdAsync(userId, cancellationToken);
        if (user is null)
        {
            return Error.NotFound("user.not_found", "User was not found.");
        }

        DateTimeOffset utcNow = _timeProvider.GetUtcNow();
        return new LateCancelPenaltyDto(
            user.Id,
            user.LateCancelCount,
            user.BookingLockedUntil,
            user.IsBookingLocked(utcNow));
    }

    public async Task<Result<UserProfileDto>> CreateDoctorAsync(
        CreateDoctorRequest request,
        CancellationToken cancellationToken = default)
    {
        Error? validationError = await ValidationHelper.ValidateAsync(_createDoctorValidator, request, cancellationToken);
        if (validationError is not null)
        {
            return validationError;
        }

        string normalizedEmail = request.Email.Trim().ToLowerInvariant();
        if (await _userRepository.ExistsByEmailAsync(normalizedEmail, cancellationToken))
        {
            return Error.Conflict("user.email_already_exists", "An account with this email already exists.");
        }

        DateTimeOffset utcNow = _timeProvider.GetUtcNow();
        User doctorUser = User.Create(
            request.FullName,
            normalizedEmail,
            "PENDING_HASH",
            UserRole.DOCTOR,
            utcNow,
            request.Phone,
            avatarUrl: null,
            request.Address,
            request.Gender,
            request.DateOfBirth);

        string passwordHash = _passwordHasher.HashPassword(doctorUser, request.Password);
        doctorUser.ChangePassword(passwordHash, utcNow);

        DoctorProfile? createdProfile = null;
        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            await _userRepository.AddAsync(doctorUser, ct);
            await _unitOfWork.SaveChangesAsync(ct);

            createdProfile = DoctorProfile.Create(
                doctorUser.Id,
                request.SpecialtyId,
                request.Degree,
                request.ExperienceYears,
                request.Bio,
                utcNow);

            await _doctorProfileRepository.AddAsync(createdProfile, ct);
            await _unitOfWork.SaveChangesAsync(ct);
        }, cancellationToken);

        if (createdProfile is not null)
        {
            doctorUser.AttachDoctorProfile(createdProfile);
        }

        _logger.LogInformation("Admin created doctor user {DoctorUserId} for specialty {SpecialtyId}.", doctorUser.Id, request.SpecialtyId);
        return doctorUser.ToProfileDto(utcNow);
    }

    public async Task<Result<PagedResult<AdminUserSummaryDto>>> GetUsersAsync(
        GetUsersQuery query,
        CancellationToken cancellationToken = default)
    {
        int page = query.Page < 1 ? 1 : query.Page;
        int pageSize = query.PageSize switch
        {
            < 1 => 20,
            > MaxPageSize => MaxPageSize,
            _ => query.PageSize
        };

        (IReadOnlyList<User> items, int totalCount) = await _userRepository.GetPagedAsync(
            page,
            pageSize,
            query.Role,
            query.Status,
            query.Search,
            cancellationToken);

        DateTimeOffset utcNow = _timeProvider.GetUtcNow();
        var mapped = items.Select(u => u.ToAdminSummaryDto(utcNow)).ToList();

        return new PagedResult<AdminUserSummaryDto>(mapped, totalCount, page, pageSize);
    }

    public async Task<Result<AdminUserSummaryDto>> UpdateUserStatusAsync(
        long targetUserId,
        long actorUserId,
        UpdateUserStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        if (targetUserId == actorUserId && request.Status == UserStatus.LOCKED)
        {
            return Error.Validation("user.cannot_lock_self", "Administrators cannot lock their own account.");
        }

        User? user = await _userRepository.GetByIdAsync(targetUserId, cancellationToken);
        if (user is null)
        {
            return Error.NotFound("user.not_found", "User was not found.");
        }

        DateTimeOffset utcNow = _timeProvider.GetUtcNow();
        user.SetStatus(request.Status, request.UnlockBooking, utcNow);

        if (request.Status == UserStatus.LOCKED)
        {
            await _refreshTokenRepository.RevokeAllForUserAsync(user.Id, utcNow, cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Admin {ActorUserId} updated status of user {TargetUserId} to {Status}.", actorUserId, targetUserId, request.Status);
        return user.ToAdminSummaryDto(utcNow);
    }

    public async Task<Result<LateCancelPenaltyDto>> IncrementLateCancelCountAsync(
        long userId,
        CancellationToken cancellationToken = default)
    {
        User? user = await _userRepository.GetByIdAsync(userId, cancellationToken);
        if (user is null)
        {
            return Error.NotFound("user.not_found", "User was not found.");
        }

        DateTimeOffset utcNow = _timeProvider.GetUtcNow();
        user.IncrementLateCancelCount(
            utcNow,
            _bookingPolicy.LateCancelLockThreshold,
            _bookingPolicy.BookingLockDurationDays,
            _bookingPolicy.LateCancelRollingWindowDays);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Incremented late cancel count for user {UserId} to {LateCancelCount}. BookingLockedUntil={BookingLockedUntil}.",
            user.Id,
            user.LateCancelCount,
            user.BookingLockedUntil);

        return new LateCancelPenaltyDto(
            user.Id,
            user.LateCancelCount,
            user.BookingLockedUntil,
            user.IsBookingLocked(utcNow));
    }
}
