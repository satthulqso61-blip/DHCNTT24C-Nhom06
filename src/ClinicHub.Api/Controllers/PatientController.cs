using ClinicHub.Api.Authorization;
using ClinicHub.Api.Extensions;
using ClinicHub.Application.Features.Users;
using ClinicHub.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicHub.Api.Controllers;

[ApiController]
[Authorize(Policy = AuthorizationPolicies.PatientOnly)]
[Route("api/patient")]
public sealed class PatientController : ControllerBase
{
    private readonly IUserService _userService;

    public PatientController(IUserService userService)
    {
        _userService = userService;
    }

    [HttpGet("me/booking-status")]
    [ProducesResponseType(typeof(LateCancelPenaltyDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetMyBookingStatus(CancellationToken cancellationToken)
    {
        long userId = User.GetRequiredUserId();
        Result<LateCancelPenaltyDto> result = await _userService.GetMyBookingStatusAsync(userId, cancellationToken);
        return result.ToActionResult(HttpContext);
    }
}
