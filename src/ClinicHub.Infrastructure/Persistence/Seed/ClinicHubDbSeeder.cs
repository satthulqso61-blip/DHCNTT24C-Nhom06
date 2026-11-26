using ClinicHub.Application.Common.Interfaces;
using ClinicHub.Domain.Entities;
using ClinicHub.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ClinicHub.Infrastructure.Persistence.Seed;

public sealed class ClinicHubDbSeeder
{
    private const string DefaultSeedPassword = "Clinic@123";

    private readonly ClinicHubDbContext _dbContext;
    private readonly IPasswordHasherService _passwordHasher;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<ClinicHubDbSeeder> _logger;

    public ClinicHubDbSeeder(
        ClinicHubDbContext dbContext,
        IPasswordHasherService passwordHasher,
        TimeProvider timeProvider,
        ILogger<ClinicHubDbSeeder> logger)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        DateTimeOffset utcNow = _timeProvider.GetUtcNow();

        await EnsureUserAsync(
            "System Administrator",
            "admin@clinichub.vn",
            UserRole.ADMIN,
            "0900000001",
            Gender.MALE,
            utcNow,
            cancellationToken);

        User doctor = await EnsureUserAsync(
            "Dr. Tran Binh",
            "doctor@clinichub.vn",
            UserRole.DOCTOR,
            "0900000002",
            Gender.MALE,
            utcNow,
            cancellationToken);

        bool hasProfile = await _dbContext.DoctorProfiles
            .AnyAsync(x => x.UserId == doctor.Id, cancellationToken);

        if (!hasProfile)
        {
            var profile = DoctorProfile.Create(
                doctor.Id,
                specialtyId: 1,
                degree: "BS.CKI",
                experienceYears: 10,
                bio: "Internal medicine specialist with 10 years of clinical experience.",
                utcNow: utcNow);

            await _dbContext.DoctorProfiles.AddAsync(profile, cancellationToken);
            await _dbContext.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("Seeded default DoctorProfile for user {UserId}.", doctor.Id);
        }

        await EnsureUserAsync(
            "Nguyen Van A",
            "patient@clinichub.vn",
            UserRole.PATIENT,
            "0900000003",
            Gender.FEMALE,
            utcNow,
            cancellationToken);
    }

    private async Task<User> EnsureUserAsync(
        string fullName,
        string email,
        UserRole role,
        string phone,
        Gender gender,
        DateTimeOffset utcNow,
        CancellationToken cancellationToken)
    {
        User? existing = await _dbContext.Users
            .FirstOrDefaultAsync(x => x.Email == email, cancellationToken);

        if (existing is not null)
        {
            return existing;
        }

        User user = User.Create(
            fullName,
            email,
            "PENDING_HASH",
            role,
            utcNow,
            phone: phone,
            gender: gender);

        user.ChangePassword(_passwordHasher.HashPassword(user, DefaultSeedPassword), utcNow);

        await _dbContext.Users.AddAsync(user, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Seeded default {Role} user with id {UserId}.", role, user.Id);
        return user;
    }
}
