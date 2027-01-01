using ClinicHub.Api.Extensions;
using ClinicHub.Application.Features.Scheduling;
using ClinicHub.Domain.Common;
using ClinicHub.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicHub.Api.Controllers;

[ApiController]
[Authorize(Roles = $"{nameof(UserRole.DOCTOR)},{nameof(UserRole.ADMIN)}")]
[Route("api/doctor/schedules")]
public sealed class DoctorSchedulesController : ControllerBase
{
    private readonly ISchedulingService _schedulingService;

    public DoctorSchedulesController(ISchedulingService schedulingService)
    {
        _schedulingService = schedulingService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ScheduleSlotDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetSchedules(
        [FromQuery] long? doctorId = null,
        [FromQuery] DateOnly? fromDate = null,
        [FromQuery] DateOnly? toDate = null,
        CancellationToken cancellationToken = default)
    {
        long actorUserId = User.GetRequiredUserId();
        bool isAdmin = User.IsInRole(nameof(UserRole.ADMIN));
        Result<IReadOnlyList<ScheduleSlotDto>> result = await _schedulingService.GetDoctorScheduleSlotsAsync(
            actorUserId,
            isAdmin,
            doctorId,
            fromDate,
            toDate,
            cancellationToken);
        return result.ToActionResult(HttpContext);
    }

    [HttpPost]
    [ProducesResponseType(typeof(ScheduleSlotDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateScheduleSlot(
        [FromBody] CreateScheduleSlotRequest request,
        CancellationToken cancellationToken)
    {
        long actorUserId = User.GetRequiredUserId();
        bool isAdmin = User.IsInRole(nameof(UserRole.ADMIN));
        Result<ScheduleSlotDto> result = await _schedulingService.CreateScheduleSlotAsync(
            actorUserId,
            isAdmin,
            request,
            cancellationToken);
        return result.ToCreatedResult(HttpContext);
    }

    [HttpPost("batch")]
    [ProducesResponseType(typeof(BatchCreateSlotsResultDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> BatchCreateScheduleSlots(
        [FromBody] BatchCreateScheduleSlotsRequest request,
        CancellationToken cancellationToken)
    {
        long actorUserId = User.GetRequiredUserId();
        bool isAdmin = User.IsInRole(nameof(UserRole.ADMIN));
        Result<BatchCreateSlotsResultDto> result = await _schedulingService.BatchCreateScheduleSlotsAsync(
            actorUserId,
            isAdmin,
            request,
            cancellationToken);
        return result.ToCreatedResult(HttpContext);
    }

    [HttpPut("{slotId:long}")]
    [ProducesResponseType(typeof(ScheduleSlotDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateScheduleSlot(
        [FromRoute] long slotId,
        [FromBody] UpdateScheduleSlotRequest request,
        CancellationToken cancellationToken)
    {
        long actorUserId = User.GetRequiredUserId();
        bool isAdmin = User.IsInRole(nameof(UserRole.ADMIN));
        Result<ScheduleSlotDto> result = await _schedulingService.UpdateScheduleSlotAsync(
            actorUserId,
            isAdmin,
            slotId,
            request,
            cancellationToken);
        return result.ToActionResult(HttpContext);
    }

    [HttpDelete("{slotId:long}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteScheduleSlot(
        [FromRoute] long slotId,
        CancellationToken cancellationToken)
    {
        long actorUserId = User.GetRequiredUserId();
        bool isAdmin = User.IsInRole(nameof(UserRole.ADMIN));
        Result result = await _schedulingService.DeleteScheduleSlotAsync(
            actorUserId,
            isAdmin,
            slotId,
            cancellationToken);
        return result.ToActionResult(HttpContext);
    }
}
