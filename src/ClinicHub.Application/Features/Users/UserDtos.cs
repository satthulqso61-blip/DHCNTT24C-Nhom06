using ClinicHub.Domain.Entities;
using ClinicHub.Domain.Enums;

namespace ClinicHub.Application.Features.Users;

public sealed record DoctorProfileDto(
    long Id,
    long UserId,
    long SpecialtyId,
    string Degree,
    int ExperienceYears,
    string? Bio);

public sealed record UserProfileDto(
    long Id,
    string FullName,
    string Email,
    string? Phone,
    string? AvatarUrl,
    string? Address,
    Gender? Gender,
    DateOnly? DateOfBirth,
    UserRole Role,
    UserStatus Status,
    int LateCancelCount,
    DateTimeOffset? BookingLockedUntil,
    bool IsBookingLocked,
    DateTimeOffset CreatedAt,
    DoctorProfileDto? DoctorProfile);

public sealed record AdminUserSummaryDto(
    long Id,
    string FullName,
    string Email,
    string? Phone,
    UserRole Role,
    UserStatus Status,
    int LateCancelCount,
    DateTimeOffset? BookingLockedUntil,
    bool IsBookingLocked,
    DateTimeOffset CreatedAt);

public sealed record LateCancelPenaltyDto(
    long UserId,
    int LateCancelCount,
    DateTimeOffset? BookingLockedUntil,
    bool IsBookingLocked);

internal static class UserMappings
{
    public static UserProfileDto ToProfileDto(this User user, DateTimeOffset utcNow)
    {
        DoctorProfileDto? doctorProfileDto = user.DoctorProfile is null
            ? null
            : new DoctorProfileDto(
                user.DoctorProfile.Id,
                user.DoctorProfile.UserId,
                user.DoctorProfile.SpecialtyId,
                user.DoctorProfile.Degree,
                user.DoctorProfile.ExperienceYears,
                user.DoctorProfile.Bio);

        return new UserProfileDto(
            user.Id,
            user.FullName,
            user.Email,
            user.Phone,
            user.AvatarUrl,
            user.Address,
            user.Gender,
            user.DateOfBirth,
            user.Role,
            user.Status,
            user.LateCancelCount,
            user.BookingLockedUntil,
            user.IsBookingLocked(utcNow),
            user.CreatedAt,
            doctorProfileDto);
    }

    public static AdminUserSummaryDto ToAdminSummaryDto(this User user, DateTimeOffset utcNow) =>
        new(
            user.Id,
            user.FullName,
            user.Email,
            user.Phone,
            user.Role,
            user.Status,
            user.LateCancelCount,
            user.BookingLockedUntil,
            user.IsBookingLocked(utcNow),
            user.CreatedAt);
}
