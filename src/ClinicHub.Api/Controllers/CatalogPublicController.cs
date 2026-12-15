using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ClinicHub.Domain.Entities;

namespace ClinicHub.Api.Controllers;

[ApiController]
[Route("api")]
public class CatalogPublicController : ControllerBase
{
    private readonly DbContext _db;
    public CatalogPublicController(DbContext db) => _db = db;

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

    // Tìm bác sĩ theo tên & lọc theo chuyên khoa; trả về mã bác sĩ cho Vai trò 3 (/booking)
    [HttpGet("doctors")]
    public IActionResult GetDoctors([FromQuery] string? search, [FromQuery] long? specialtyId)
    {
        return Ok(new { message = "Danh sách bác sĩ công khai theo search & specialtyId", search, specialtyId });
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
