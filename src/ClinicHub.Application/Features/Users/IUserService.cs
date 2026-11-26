using ClinicHub.Application.Common.Models;
using ClinicHub.Domain.Common;

namespace ClinicHub.Application.Features.Users;

public interface IUserService
{
    Task<Result<UserProfileDto>> GetCurrentUserProfileAsync(long userId, CancellationToken cancellationToken = default);
    Task<Result<UserProfileDto>> UpdateCurrentUserProfileAsync(long userId, UpdateMyProfileRequest request, CancellationToken cancellationToken = default);
    Task<Result> ChangePasswordAsync(long userId, ChangePasswordRequest request, CancellationToken cancellationToken = default);
    Task<Result<DoctorProfileDto>> GetMyDoctorProfileAsync(long userId, CancellationToken cancellationToken = default);
    Task<Result<LateCancelPenaltyDto>> GetMyBookingStatusAsync(long userId, CancellationToken cancellationToken = default);
    Task<Result<UserProfileDto>> CreateDoctorAsync(CreateDoctorRequest request, CancellationToken cancellationToken = default);
    Task<Result<PagedResult<AdminUserSummaryDto>>> GetUsersAsync(GetUsersQuery query, CancellationToken cancellationToken = default);
    Task<Result<AdminUserSummaryDto>> UpdateUserStatusAsync(long targetUserId, long actorUserId, UpdateUserStatusRequest request, CancellationToken cancellationToken = default);
    Task<Result<LateCancelPenaltyDto>> IncrementLateCancelCountAsync(long userId, CancellationToken cancellationToken = default);
}
