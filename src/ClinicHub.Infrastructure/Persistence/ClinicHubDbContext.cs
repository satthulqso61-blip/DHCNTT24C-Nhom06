using ClinicHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ClinicHub.Infrastructure.Persistence;

public sealed class ClinicHubDbContext : DbContext
{
    public ClinicHubDbContext(DbContextOptions<ClinicHubDbContext> options)
        : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<DoctorProfile> DoctorProfiles => Set<DoctorProfile>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    // Bảng của Vai trò 2 (Danh mục phòng khám - Thông)
    public DbSet<Specialty> Specialties => Set<Specialty>();
    public DbSet<MedicalService> MedicalServices => Set<MedicalService>();
    public DbSet<NewsArticle> NewsArticles => Set<NewsArticle>();
    public DbSet<ClinicInfo> ClinicInfos => Set<ClinicInfo>();

    // Bảng tạm của Vai trò 3 (Lịch hẹn) + Bảng Vai trò 4 (Phiếu QR & Hồ sơ khám)
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<CheckInToken> CheckInTokens => Set<CheckInToken>();
    public DbSet<MedicalRecord> MedicalRecords => Set<MedicalRecord>();
    public DbSet<Prescription> Prescriptions => Set<Prescription>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ClinicHubDbContext).Assembly);
    }
}
