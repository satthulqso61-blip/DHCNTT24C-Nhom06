using ClinicHub.Application.Common.Interfaces;
using ClinicHub.Infrastructure.Persistence;
using ClinicHub.Infrastructure.Persistence.Repositories;
using ClinicHub.Infrastructure.Persistence.Seed;
using ClinicHub.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace ClinicHub.Infrastructure;

public static class DependencyInjection
{
    public const string DevInMemoryDatabaseName = "ClinicHubDevDb";

    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration,
        bool isDevelopment = false)
    {
        services.AddSingleton(TimeProvider.System);
        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.Configure<QrTicketOptions>(configuration.GetSection(QrTicketOptions.SectionName));

        string? connectionString = configuration.GetConnectionString("DefaultConnection");
        bool? useInMemorySetting = configuration.GetValue<bool?>("UseInMemoryDatabase");

        bool useInMemory = ResolveUseInMemory(useInMemorySetting, connectionString, isDevelopment);

        if (useInMemory)
        {
            services.AddDbContext<ClinicHubDbContext>(options =>
                options.UseInMemoryDatabase(DevInMemoryDatabaseName));
        }
        else
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException("ConnectionStrings:DefaultConnection is required when not using InMemory database.");
            }

            services.AddDbContext<ClinicHubDbContext>(options =>
                options.UseNpgsql(connectionString, npgsql =>
                {
                    npgsql.MigrationsAssembly(typeof(ClinicHubDbContext).Assembly.FullName);
                    npgsql.EnableRetryOnFailure(3);
                }));
        }

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IDoctorProfileRepository, DoctorProfileRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<IScheduleSlotRepository, ScheduleSlotRepository>();
        services.AddScoped<IAppointmentRepository, AppointmentRepository>();
        services.AddScoped<ICheckInTokenRepository, CheckInTokenRepository>();
        services.AddScoped<IMedicalRecordRepository, MedicalRecordRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        services.AddSingleton<IPasswordHasherService, PasswordHasherService>();
        services.AddSingleton<IJwtTokenService, JwtTokenService>();
        services.AddSingleton<IQrTokenService, QrTokenService>();
        services.AddScoped<ClinicHubDbSeeder>();

        return services;
    }

    private static bool ResolveUseInMemory(
        bool? useInMemorySetting,
        string? connectionString,
        bool isDevelopment)
    {
        if (useInMemorySetting.HasValue)
        {
            return useInMemorySetting.Value;
        }

        if (!isDevelopment)
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return true;
        }

        return !CanConnectToPostgresQuickly(connectionString);
    }

    private static bool CanConnectToPostgresQuickly(string connectionString)
    {
        try
        {
            var csb = new NpgsqlConnectionStringBuilder(connectionString)
            {
                Timeout = 2
            };
            using var conn = new NpgsqlConnection(csb.ConnectionString);
            conn.Open();
            return true;
        }
        catch
        {
            return false;
        }
    }
}
