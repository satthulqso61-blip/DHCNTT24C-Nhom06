using ClinicHub.Api.Authorization;
using ClinicHub.Api.Extensions;
using ClinicHub.Application.Common.Models;
using ClinicHub.Application.Features.Users;
using ClinicHub.Application.Features.Visits;
using ClinicHub.Domain.Common;
using ClinicHub.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicHub.Api.Controllers;

[ApiController]
[Authorize(Policy = AuthorizationPolicies.AdminOnly)]
[Route("api/admin")]
public sealed class AdminController : ControllerBase
{
    private readonly IUserService _userService;
    private readonly IVisitService _visitService;

    public AdminController(IUserService userService, IVisitService visitService)
    {
        _userService = userService;
        _visitService = visitService;
    }

    [HttpPost("doctors")]
    [ProducesResponseType(typeof(UserProfileDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateDoctor(
        [FromBody] CreateDoctorRequest request,
        CancellationToken cancellationToken)
    {
        Result<UserProfileDto> result = await _userService.CreateDoctorAsync(request, cancellationToken);
        return result.ToCreatedResult(HttpContext);
    }

    [HttpGet("users")]
    [ProducesResponseType(typeof(PagedResult<AdminUserSummaryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetUsers(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] UserRole? role = null,
        [FromQuery] UserStatus? status = null,
        [FromQuery] string? search = null,
        CancellationToken cancellationToken = default)
    {
        var query = new GetUsersQuery(page, pageSize, role, status, search);
        Result<PagedResult<AdminUserSummaryDto>> result = await _userService.GetUsersAsync(query, cancellationToken);
        return result.ToActionResult(HttpContext);
    }

    [HttpPatch("users/{id:long}/status")]
    [ProducesResponseType(typeof(AdminUserSummaryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateUserStatus(
        [FromRoute] long id,
        [FromBody] UpdateUserStatusRequest request,
        CancellationToken cancellationToken)
    {
        long actorUserId = User.GetRequiredUserId();
        Result<AdminUserSummaryDto> result = await _userService.UpdateUserStatusAsync(
            id,
            actorUserId,
            request,
            cancellationToken);

        return result.ToActionResult(HttpContext);
    }

    [HttpPost("check-ins/verify")]
    [ProducesResponseType(typeof(QrVerificationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> VerifyQrCheckIn(
        [FromBody] QrCheckInRequest request,
        CancellationToken cancellationToken)
    {
        long actorUserId = User.GetRequiredUserId();
        Result<QrVerificationDto> result =
            await _visitService.VerifyQrCheckInAsync(actorUserId, isAdmin: true, request, cancellationToken);
        return result.ToActionResult(HttpContext);
    }

    [HttpPost("check-ins/confirm")]
    [ProducesResponseType(typeof(CheckInResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ConfirmQrCheckIn(
        [FromBody] QrCheckInRequest request,
        CancellationToken cancellationToken)
    {
        long actorUserId = User.GetRequiredUserId();
        Result<CheckInResultDto> result =
            await _visitService.ConfirmQrCheckInAsync(actorUserId, isAdmin: true, request, cancellationToken);
        return result.ToActionResult(HttpContext);
    }

    [HttpPatch("appointments/{appointmentId:long}/payment/confirm")]
    [ProducesResponseType(typeof(PaymentConfirmationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ConfirmPayment(
        [FromRoute] long appointmentId,
        [FromBody] ConfirmPaymentRequest request,
        CancellationToken cancellationToken)
    {
        long adminUserId = User.GetRequiredUserId();
        Result<PaymentConfirmationDto> result =
            await _visitService.ConfirmPaymentAsync(adminUserId, appointmentId, request, cancellationToken);
        return result.ToActionResult(HttpContext);
    }
}
