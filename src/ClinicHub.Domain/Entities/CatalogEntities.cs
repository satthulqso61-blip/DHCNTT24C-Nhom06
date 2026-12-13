using System;
using System.Collections.Generic;

namespace ClinicHub.Domain.Entities;

public class Specialty
{
    public long Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? IconUrl { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<MedicalService> Services { get; set; } = new List<MedicalService>();
}

public class MedicalService
{
    public long Id { get; set; }
    public long SpecialtyId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int DurationMinutes { get; set; } = 30;
    public string? ImageUrl { get; set; }
    public bool IsActive { get; set; } = true;

    public Specialty? Specialty { get; set; }
}

public class NewsArticle
{
    public long Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Category { get; set; } = "Tin tức y tế";
    public string Summary { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string? ThumbnailUrl { get; set; }
    public bool IsPublished { get; set; } = true;
    public DateTime PublishedAt { get; set; } = DateTime.UtcNow;
}

public class ClinicInfo
{
    public int Id { get; set; } = 1;
    public string ClinicName { get; set; } = "Phòng khám Đa khoa ClinicHub";
    public string Slogan { get; set; } = "Chăm sóc tận tâm — Đặt lịch nhanh chóng";
    public string AboutContent { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string Hotline { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string WorkingHours { get; set; } = "07:30 - 20:00 (Thứ 2 - Chủ nhật)";
}
