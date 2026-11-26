using ClinicHub.Domain.Enums;

namespace ClinicHub.Application.Features.Users;

public sealed record UpdateMyProfileRequest(
    string FullName,
    string? Phone,
    string? AvatarUrl,
    string? Address,
    Gender? Gender,
    DateOnly? DateOfBirth);

public sealed record ChangePasswordRequest(
    string CurrentPassword,
    string NewPassword);

public sealed record CreateDoctorRequest(
    string FullName,
    string Email,
    string Password,
    string? Phone,
    string? Address,
    Gender? Gender,
    DateOnly? DateOfBirth,
    long SpecialtyId,
    string Degree,
    int ExperienceYears,
    string? Bio);

public sealed record UpdateUserStatusRequest(
    UserStatus Status,
    bool UnlockBooking = true);

public sealed record GetUsersQuery(
    int Page = 1,
    int PageSize = 20,
    UserRole? Role = null,
    UserStatus? Status = null,
    string? Search = null);
