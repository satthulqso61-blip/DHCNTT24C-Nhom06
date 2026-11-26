using ClinicHub.Api.Authorization;
using ClinicHub.Api.Extensions;
using ClinicHub.Application.Features.Users;
using ClinicHub.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicHub.Api.Controllers;

[ApiController]
[Authorize(Policy = AuthorizationPolicies.DoctorOnly)]
[Route("api/doctor")]
public sealed class DoctorController : ControllerBase
{
    private readonly IUserService _userService;

    public DoctorController(IUserService userService)
    {
        _userService = userService;
    }

    [HttpGet("me/profile")]
    [ProducesResponseType(typeof(DoctorProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetMyDoctorProfile(CancellationToken cancellationToken)
    {
        long userId = User.GetRequiredUserId();
        Result<DoctorProfileDto> result = await _userService.GetMyDoctorProfileAsync(userId, cancellationToken);
        return result.ToActionResult(HttpContext);
    }
}
