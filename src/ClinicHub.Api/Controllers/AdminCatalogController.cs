using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ClinicHub.Domain.Entities;

namespace ClinicHub.Api.Controllers;

[ApiController]
[Route("api/admin/catalog")]
[Authorize(Roles = "ADMIN")]
public class AdminCatalogController : ControllerBase
{
    private readonly DbContext _db;
    private readonly IWebHostEnvironment _env;

    public AdminCatalogController(DbContext db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
    }

    [HttpPost("upload")]
    public async Task<IActionResult> UploadImage(IFormFile file)
    {
        if (file == null || file.Length == 0) return BadRequest("Vui lòng chọn tệp ảnh.");
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (ext is not (".jpg" or ".jpeg" or ".png" or ".webp"))
            return BadRequest("Chỉ hỗ trợ định dạng .jpg, .png, .webp.");

        var uploadsDir = Path.Combine(_env.WebRootPath ?? "wwwroot", "uploads");
        Directory.CreateDirectory(uploadsDir);
        var fileName = $"{Guid.NewGuid()}{ext}";
        await using var stream = System.IO.File.Create(Path.Combine(uploadsDir, fileName));
        await file.CopyToAsync(stream);
        return Ok(new { url = $"/uploads/{fileName}" });
    }

    [HttpPost("specialties")]
    public async Task<IActionResult> CreateSpecialty([FromBody] Specialty dto)
    {
        _db.Set<Specialty>().Add(dto);
        await _db.SaveChangesAsync();
        return Ok(dto);
    }

    [HttpPut("specialties/{id:long}")]
    public async Task<IActionResult> UpdateSpecialty(long id, [FromBody] Specialty dto)
    {
        var item = await _db.Set<Specialty>().FindAsync(id);
        if (item == null) return NotFound();
        item.Name = dto.Name;
        item.Description = dto.Description;
        item.IconUrl = dto.IconUrl;
        item.IsActive = dto.IsActive;
        await _db.SaveChangesAsync();
        return Ok(item);
    }

    [HttpDelete("specialties/{id:long}")]
    public async Task<IActionResult> DeleteSpecialty(long id)
    {
        var item = await _db.Set<Specialty>().FindAsync(id);
        if (item == null) return NotFound();
        _db.Remove(item);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPost("services")]
    public async Task<IActionResult> CreateService([FromBody] MedicalService dto)
    {
        _db.Set<MedicalService>().Add(dto);
        await _db.SaveChangesAsync();
        return Ok(dto);
    }

    [HttpPut("services/{id:long}")]
    public async Task<IActionResult> UpdateService(long id, [FromBody] MedicalService dto)
    {
        var item = await _db.Set<MedicalService>().FindAsync(id);
        if (item == null) return NotFound();
        item.SpecialtyId = dto.SpecialtyId;
        item.Name = dto.Name;
        item.Description = dto.Description;
        item.Price = dto.Price;
        item.DurationMinutes = dto.DurationMinutes;
        item.IsActive = dto.IsActive;
        await _db.SaveChangesAsync();
        return Ok(item);
    }

    [HttpPost("news")]
    public async Task<IActionResult> CreateNews([FromBody] NewsArticle dto)
    {
        _db.Set<NewsArticle>().Add(dto);
        await _db.SaveChangesAsync();
        return Ok(dto);
    }

    [HttpPut("clinic-info")]
    public async Task<IActionResult> UpdateClinicInfo([FromBody] ClinicInfo dto)
    {
        var info = await _db.Set<ClinicInfo>().FirstOrDefaultAsync();
        if (info == null) _db.Set<ClinicInfo>().Add(dto);
        else
        {
            info.ClinicName = dto.ClinicName;
            info.Slogan = dto.Slogan;
            info.AboutContent = dto.AboutContent;
            info.Address = dto.Address;
            info.Hotline = dto.Hotline;
            info.Email = dto.Email;
            info.WorkingHours = dto.WorkingHours;
        }
        await _db.SaveChangesAsync();
        return Ok(dto);
    }
}
