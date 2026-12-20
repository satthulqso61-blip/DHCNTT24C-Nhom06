using ClinicHub.Api.Authorization;
using ClinicHub.Api.Extensions;
using ClinicHub.Application.Features.Users;
using ClinicHub.Application.Features.Visits;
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
    private readonly IVisitService _visitService;

    public DoctorController(IUserService userService, IVisitService visitService)
    {
        _userService = userService;
        _visitService = visitService;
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

    [HttpGet("appointments/today")]
    [ProducesResponseType(typeof(IReadOnlyList<DoctorAppointmentItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetTodayAppointments(
        [FromQuery] DateOnly? date = null,
        CancellationToken cancellationToken = default)
    {
        long userId = User.GetRequiredUserId();
        Result<IReadOnlyList<DoctorAppointmentItemDto>> result =
            await _visitService.GetDoctorAppointmentsByDateAsync(userId, date, cancellationToken);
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
        long userId = User.GetRequiredUserId();
        Result<QrVerificationDto> result =
            await _visitService.VerifyQrCheckInAsync(userId, isAdmin: false, request, cancellationToken);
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
        long userId = User.GetRequiredUserId();
        Result<CheckInResultDto> result =
            await _visitService.ConfirmQrCheckInAsync(userId, isAdmin: false, request, cancellationToken);
        return result.ToActionResult(HttpContext);
    }

    [HttpPost("medical-records")]
    [ProducesResponseType(typeof(MedicalRecordDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> SaveMedicalRecord(
        [FromBody] SaveMedicalRecordRequest request,
        CancellationToken cancellationToken)
    {
        long userId = User.GetRequiredUserId();
        Result<MedicalRecordDto> result =
            await _visitService.SaveMedicalRecordAsync(userId, request, cancellationToken);
        return result.ToActionResult(HttpContext);
    }

    [HttpPut("medical-records/{medicalRecordId:long}")]
    [ProducesResponseType(typeof(MedicalRecordDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateMedicalRecord(
        [FromRoute] long medicalRecordId,
        [FromBody] UpdateMedicalRecordRequest request,
        CancellationToken cancellationToken)
    {
        long userId = User.GetRequiredUserId();
        Result<MedicalRecordDto> result =
            await _visitService.UpdateMedicalRecordAsync(userId, medicalRecordId, request, cancellationToken);
        return result.ToActionResult(HttpContext);
    }

    [HttpPost("medical-records/{medicalRecordId:long}/finalize")]
    [ProducesResponseType(typeof(MedicalRecordDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> FinalizeMedicalRecord(
        [FromRoute] long medicalRecordId,
        CancellationToken cancellationToken)
    {
        long userId = User.GetRequiredUserId();
        Result<MedicalRecordDto> result =
            await _visitService.FinalizeMedicalRecordAsync(userId, medicalRecordId, cancellationToken);
        return result.ToActionResult(HttpContext);
    }

    [HttpPost("appointments/{appointmentId:long}/complete")]
    [ProducesResponseType(typeof(DoctorAppointmentItemDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> MarkAppointmentCompleted(
        [FromRoute] long appointmentId,
        CancellationToken cancellationToken)
    {
        long userId = User.GetRequiredUserId();
        Result<DoctorAppointmentItemDto> result =
            await _visitService.MarkAppointmentCompletedAsync(userId, appointmentId, cancellationToken);
        return result.ToActionResult(HttpContext);
    }

    [HttpGet("medical-records/{medicalRecordId:long}")]
    [ProducesResponseType(typeof(MedicalRecordDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetMedicalRecordDetail(
        [FromRoute] long medicalRecordId,
        CancellationToken cancellationToken)
    {
        long userId = User.GetRequiredUserId();
        Result<MedicalRecordDto> result =
            await _visitService.GetMedicalRecordForDoctorAsync(userId, medicalRecordId, cancellationToken);
        return result.ToActionResult(HttpContext);
    }
}
