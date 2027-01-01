using ClinicHub.Application.Common.Interfaces;
using ClinicHub.Domain.Entities;
using ClinicHub.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ClinicHub.Infrastructure.Persistence.Seed;

public sealed class ClinicHubDbSeeder
{
    private const string DefaultSeedPassword = "Clinic@123";
    public static string GetDevTodayQrPayload(DateOnly clinicToday) =>
        $"CH1:dev-seed-today-qr-{clinicToday:yyyyMMdd}";
    private const string SeedUncheckedAppointmentCodePrefix = "APT-SEED-CHECKIN";
    private const string SeedCheckedInAppointmentCodePrefix = "APT-SEED-RECORD";

    private readonly ClinicHubDbContext _dbContext;
    private readonly IPasswordHasherService _passwordHasher;
    private readonly IQrTokenService _qrTokenService;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<ClinicHubDbSeeder> _logger;

    public ClinicHubDbSeeder(
        ClinicHubDbContext dbContext,
        IPasswordHasherService passwordHasher,
        IQrTokenService qrTokenService,
        TimeProvider timeProvider,
        ILogger<ClinicHubDbSeeder> logger)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
        _qrTokenService = qrTokenService;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        DateTimeOffset utcNow = _timeProvider.GetUtcNow();

        User admin = await EnsureUserAsync(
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

        DoctorProfile? profile = await _dbContext.DoctorProfiles
            .FirstOrDefaultAsync(x => x.UserId == doctor.Id, cancellationToken);

        if (profile is null)
        {
            profile = DoctorProfile.Create(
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

        User patient = await EnsureUserAsync(
            "Nguyen Van A",
            "patient@clinichub.vn",
            UserRole.PATIENT,
            "0900000003",
            Gender.FEMALE,
            utcNow,
            cancellationToken);

        await EnsureRole3SeedScheduleSlotsAsync(profile, utcNow, cancellationToken);
        await EnsureRole4SeedAppointmentsAsync(admin, profile, patient, utcNow, cancellationToken);
    }

    private async Task EnsureRole3SeedScheduleSlotsAsync(
        DoctorProfile doctorProfile,
        DateTimeOffset utcNow,
        CancellationToken cancellationToken)
    {
        bool hasAnySlots = await _dbContext.ScheduleSlots
            .AnyAsync(x => x.DoctorId == doctorProfile.Id, cancellationToken);

        if (hasAnySlots)
        {
            return;
        }

        DateOnly clinicToday = _qrTokenService.GetClinicDate(utcNow);
        DateOnly clinicTomorrow = clinicToday.AddDays(1);
        (DateTimeOffset tomorrowDayStartUtc, _) = _qrTokenService.GetDayWindowUtc(clinicTomorrow);

        var slots = new List<ScheduleSlot>();
        // Seed morning shift (08:00 - 11:30, 30-min slots) and afternoon shift (13:30 - 16:30) for tomorrow
        for (int i = 0; i < 7; i++)
        {
            DateTimeOffset start = tomorrowDayStartUtc.AddHours(8).AddMinutes(i * 30);
            slots.Add(ScheduleSlot.Create(doctorProfile.Id, clinicTomorrow, start, start.AddMinutes(30), utcNow));
        }

        for (int i = 0; i < 6; i++)
        {
            DateTimeOffset start = tomorrowDayStartUtc.AddHours(13).AddMinutes(30 + i * 30);
            slots.Add(ScheduleSlot.Create(doctorProfile.Id, clinicTomorrow, start, start.AddMinutes(30), utcNow));
        }

        await _dbContext.ScheduleSlots.AddRangeAsync(slots, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Seeded {Count} ScheduleSlots for doctor {DoctorId} on {Date}.", slots.Count, doctorProfile.Id, clinicTomorrow);
    }

    private async Task EnsureRole4SeedAppointmentsAsync(
        User admin,
        DoctorProfile doctorProfile,
        User patient,
        DateTimeOffset utcNow,
        CancellationToken cancellationToken)
    {
        DateOnly clinicToday = _qrTokenService.GetClinicDate(utcNow);
        (DateTimeOffset validFromUtc, DateTimeOffset expiresAtUtc) = _qrTokenService.GetDayWindowUtc(clinicToday);
        long? firstServiceId = await _dbContext.MedicalServices
            .Select(s => (long?)s.Id)
            .FirstOrDefaultAsync(cancellationToken);

        // 1) Lịch hẹn hôm nay CHƯA check-in (Confirmed) kèm mã QR hợp lệ cố định để test quét/dán
        string uncheckedCode = $"{SeedUncheckedAppointmentCodePrefix}-{clinicToday:yyyyMMdd}";
        Appointment? uncheckedAppointment = await _dbContext.Appointments
            .FirstOrDefaultAsync(x => x.AppointmentCode == uncheckedCode, cancellationToken);

        if (uncheckedAppointment is null)
        {
            DateTimeOffset start1Utc = validFromUtc.AddHours(9);
            DateTimeOffset end1Utc = start1Utc.AddMinutes(30);

            uncheckedAppointment = Appointment.Create(
                uncheckedCode,
                patient.Id,
                doctorProfile.Id,
                clinicToday,
                start1Utc,
                end1Utc,
                utcNow,
                medicalServiceId: firstServiceId,
                symptomsNote: "Sốt nhẹ, đau họng 2 ngày (Dữ liệu mẫu test QR check-in)");

            await _dbContext.Appointments.AddAsync(uncheckedAppointment, cancellationToken);
            await _dbContext.SaveChangesAsync(cancellationToken);

            string devQrPayload = GetDevTodayQrPayload(clinicToday);
            string? tokenHash = _qrTokenService.HashPayload(devQrPayload);
            if (!string.IsNullOrEmpty(tokenHash))
            {
                bool hashExists = await _dbContext.CheckInTokens
                    .AnyAsync(t => t.TokenHash == tokenHash, cancellationToken);

                if (!hashExists)
                {
                    CheckInToken qrToken = CheckInToken.Create(
                        uncheckedAppointment.Id,
                        tokenHash,
                        validFromUtc,
                        expiresAtUtc,
                        utcNow);

                    await _dbContext.CheckInTokens.AddAsync(qrToken, cancellationToken);
                    await _dbContext.SaveChangesAsync(cancellationToken);
                }
            }

            _logger.LogInformation(
                "Seeded today's CONFIRMED appointment {AppointmentCode} (Id={AppointmentId}) with QR payload: {QrPayload}",
                uncheckedAppointment.AppointmentCode,
                uncheckedAppointment.Id,
                devQrPayload);
        }

        // 2) Lịch hẹn hôm nay ĐÃ check-in (CheckedIn) & đã thanh toán để test form hồ sơ khám (/doctor/records/:id)
        string checkedInCode = $"{SeedCheckedInAppointmentCodePrefix}-{clinicToday:yyyyMMdd}";
        Appointment? checkedInAppointment = await _dbContext.Appointments
            .FirstOrDefaultAsync(x => x.AppointmentCode == checkedInCode, cancellationToken);

        if (checkedInAppointment is null)
        {
            DateTimeOffset start2Utc = validFromUtc.AddHours(10);
            DateTimeOffset end2Utc = start2Utc.AddMinutes(30);

            checkedInAppointment = Appointment.Create(
                checkedInCode,
                patient.Id,
                doctorProfile.Id,
                clinicToday,
                start2Utc,
                end2Utc,
                utcNow,
                medicalServiceId: firstServiceId,
                symptomsNote: "Đau đầu, chóng mặt nhẹ khi thay đổi tư thế (Dữ liệu mẫu test hồ sơ khám)");

            checkedInAppointment.CheckIn(utcNow.AddMinutes(-15));
            checkedInAppointment.ConfirmPayment(admin.Id, utcNow.AddMinutes(-20), "Đã xác nhận thanh toán mẫu (Seed)");

            await _dbContext.Appointments.AddAsync(checkedInAppointment, cancellationToken);
            await _dbContext.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Seeded today's CHECKED-IN appointment {AppointmentCode} (Id={AppointmentId}) ready for medical record testing.",
                checkedInAppointment.AppointmentCode,
                checkedInAppointment.Id);
        }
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
