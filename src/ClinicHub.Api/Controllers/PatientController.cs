using ClinicHub.Api.Authorization;
using ClinicHub.Api.Extensions;
using ClinicHub.Application.Common.Models;
using ClinicHub.Application.Features.Users;
using ClinicHub.Application.Features.Visits;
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
    private readonly IVisitService _visitService;

    public PatientController(IUserService userService, IVisitService visitService)
    {
        _userService = userService;
        _visitService = visitService;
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

    [HttpGet("appointments/{appointmentId:long}/qr-ticket")]
    [ProducesResponseType(typeof(QrTicketDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> GetQrTicket(
        [FromRoute] long appointmentId,
        CancellationToken cancellationToken)
    {
        long userId = User.GetRequiredUserId();
        Result<QrTicketDto> result = await _visitService.IssueQrTicketAsync(userId, appointmentId, cancellationToken);
        return result.ToActionResult(HttpContext);
    }

    [HttpPost("appointments/{appointmentId:long}/qr-ticket")]
    [ProducesResponseType(typeof(QrTicketDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> IssueQrTicket(
        [FromRoute] long appointmentId,
        CancellationToken cancellationToken)
    {
        long userId = User.GetRequiredUserId();
        Result<QrTicketDto> result = await _visitService.IssueQrTicketAsync(userId, appointmentId, cancellationToken);
        return result.ToCreatedResult(HttpContext);
    }

    [HttpGet("me/medical-records")]
    [ProducesResponseType(typeof(PagedResult<MedicalRecordSummaryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetMyMedicalRecords(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        long userId = User.GetRequiredUserId();
        Result<PagedResult<MedicalRecordSummaryDto>> result =
            await _visitService.GetPatientMedicalRecordsAsync(userId, page, pageSize, cancellationToken);
        return result.ToActionResult(HttpContext);
    }

    [HttpGet("me/medical-records/{medicalRecordId:long}")]
    [ProducesResponseType(typeof(MedicalRecordDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetMyMedicalRecordDetail(
        [FromRoute] long medicalRecordId,
        CancellationToken cancellationToken)
    {
        long userId = User.GetRequiredUserId();
        Result<MedicalRecordDto> result =
            await _visitService.GetMedicalRecordForPatientAsync(userId, medicalRecordId, cancellationToken);
        return result.ToActionResult(HttpContext);
    }
}
