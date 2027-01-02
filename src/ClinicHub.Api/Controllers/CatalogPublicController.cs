using ClinicHub.Api.Extensions;
using ClinicHub.Application.Features.Scheduling;
using ClinicHub.Domain.Common;
using ClinicHub.Domain.Entities;
using ClinicHub.Domain.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClinicHub.Api.Controllers;

[ApiController]
[Route("api")]
public class CatalogPublicController : ControllerBase
{
    private readonly DbContext _db;
    private readonly ISchedulingService _schedulingService;

    public CatalogPublicController(DbContext db, ISchedulingService schedulingService)
    {
        _db = db;
        _schedulingService = schedulingService;
    }

    // Giao tiếp Vai trò 1 (Tân): GET /api/specialties cho modal cấp tài khoản bác sĩ
    [HttpGet("specialties")]
    public async Task<IActionResult> GetSpecialties()
    {
        var items = await _db.Set<Specialty>()
            .Where(s => s.IsActive)
            .OrderBy(s => s.Name)
            .Select(s => new { s.Id, s.Name, s.Slug, s.Description, s.IconUrl })
            .ToListAsync();
        return Ok(items);
    }

    // Tìm bác sĩ theo tên & lọc theo chuyên khoa; trả về mã bác sĩ cho Vai trò 3 (/appointments/book)
    [HttpGet("doctors")]
    public async Task<IActionResult> GetDoctors(
        [FromQuery] string? search,
        [FromQuery] long? specialtyId,
        CancellationToken cancellationToken = default)
    {
        var query = from d in _db.Set<DoctorProfile>().AsNoTracking()
                    join u in _db.Set<User>().AsNoTracking() on d.UserId equals u.Id
                    join s in _db.Set<Specialty>().AsNoTracking() on d.SpecialtyId equals s.Id into specJoin
                    from spec in specJoin.DefaultIfEmpty()
                    where u.Status == UserStatus.ACTIVE
                    select new
                    {
                        id = d.Id,
                        userId = u.Id,
                        fullName = u.FullName,
                        avatarUrl = u.AvatarUrl,
                        degree = d.Degree ?? "Bác sĩ",
                        specialtyId = d.SpecialtyId,
                        specialtyName = spec != null ? spec.Name : "Đa khoa",
                        experienceYears = d.ExperienceYears,
                        bio = d.Bio ?? string.Empty
                    };

        if (specialtyId.HasValue)
        {
            query = query.Where(x => x.specialtyId == specialtyId.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            string pattern = search.Trim().ToLowerInvariant();
            query = query.Where(x =>
                x.fullName.ToLower().Contains(pattern) ||
                x.degree.ToLower().Contains(pattern));
        }

        var doctors = await query.OrderBy(x => x.fullName).ToListAsync(cancellationToken);
        return Ok(doctors);
    }

    [HttpGet("doctors/{doctorId:long}/slots")]
    [ProducesResponseType(typeof(IReadOnlyList<ScheduleSlotDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetAvailableDoctorSlots(
        [FromRoute] long doctorId,
        [FromQuery] DateOnly date,
        CancellationToken cancellationToken = default)
    {
        Result<IReadOnlyList<ScheduleSlotDto>> result =
            await _schedulingService.GetAvailableSlotsByDoctorAsync(doctorId, date, cancellationToken);
        return result.ToActionResult(HttpContext);
    }

    [HttpGet("services")]
    public async Task<IActionResult> GetServices([FromQuery] long? specialtyId)
    {
        var query = _db.Set<MedicalService>().Where(s => s.IsActive);
        if (specialtyId.HasValue) query = query.Where(s => s.SpecialtyId == specialtyId.Value);
        return Ok(await query.ToListAsync());
    }

    [HttpGet("news")]
    public async Task<IActionResult> GetNews()
    {
        var items = await _db.Set<NewsArticle>()
            .Where(n => n.IsPublished)
            .OrderByDescending(n => n.PublishedAt)
            .ToListAsync();
        return Ok(items);
    }

    [HttpGet("clinic-info")]
    public async Task<IActionResult> GetClinicInfo()
    {
        var info = await _db.Set<ClinicInfo>().FirstOrDefaultAsync();
        return Ok(info);
    }
}
