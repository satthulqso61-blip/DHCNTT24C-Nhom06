using System.Text;
using System.Text.Json.Serialization;
using ClinicHub.Api.Authorization;
using ClinicHub.Api.Middleware;
using ClinicHub.Application;
using ClinicHub.Application.Common.Options;
using ClinicHub.Domain.Enums;
using ClinicHub.Infrastructure;
using ClinicHub.Infrastructure.Persistence;
using ClinicHub.Infrastructure.Persistence.Seed;
using ClinicHub.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<BookingPolicyOptions>(
    builder.Configuration.GetSection(BookingPolicyOptions.SectionName));

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration, builder.Environment.IsDevelopment());

builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendCors", policy =>
    {
        policy
            .WithOrigins("http://localhost:5173")
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

JwtOptions jwtOptions = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        byte[] keyBytes = string.IsNullOrWhiteSpace(jwtOptions.SecretKey)
            ? new byte[32]
            : Encoding.UTF8.GetBytes(jwtOptions.SecretKey);

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtOptions.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(keyBytes),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });

builder.Services.AddAuthorizationBuilder()
    .AddPolicy(AuthorizationPolicies.AdminOnly, policy => policy.RequireRole(nameof(UserRole.ADMIN)))
    .AddPolicy(AuthorizationPolicies.DoctorOnly, policy => policy.RequireRole(nameof(UserRole.DOCTOR)))
    .AddPolicy(AuthorizationPolicies.PatientOnly, policy => policy.RequireRole(nameof(UserRole.PATIENT)));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "ClinicHub API",
        Version = "v1",
        Description = "ClinicHub Appointment Booking System API (.NET 10 Clean Architecture)"
    });

    var bearerScheme = new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Description = "Enter JWT Bearer token. Example: Bearer {your_token}",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Reference = new OpenApiReference
        {
            Type = ReferenceType.SecurityScheme,
            Id = JwtBearerDefaults.AuthenticationScheme
        }
    };

    options.AddSecurityDefinition(JwtBearerDefaults.AuthenticationScheme, bearerScheme);
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            bearerScheme,
            Array.Empty<string>()
        }
    });
});

builder.Services.AddHealthChecks();

WebApplication app = builder.Build();

app.UseExceptionHandler();

if (!app.Environment.IsProduction())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "ClinicHub API v1");
    });
}

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}
app.UseCors("FrontendCors");

app.UseAuthentication();
app.UseMiddleware<RbacAndAccountStatusMiddleware>();
app.UseAuthorization();

app.MapHealthChecks("/health/live");
app.MapHealthChecks("/health/ready");
app.MapControllers();

if (app.Environment.IsDevelopment())
{
    using IServiceScope scope = app.Services.CreateScope();
    ClinicHubDbContext dbContext = scope.ServiceProvider.GetRequiredService<ClinicHubDbContext>();
    ILogger<Program> startupLogger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

    if (dbContext.Database.IsRelational())
    {
        startupLogger.LogInformation("Using relational database provider ({Provider}). Applying EF Core migrations...", dbContext.Database.ProviderName);
        await dbContext.Database.MigrateAsync();
    }
    else
    {
        startupLogger.LogInformation("Using InMemory database ({DatabaseName}) for Development.", ClinicHub.Infrastructure.DependencyInjection.DevInMemoryDatabaseName);
        await dbContext.Database.EnsureCreatedAsync();
    }

    ClinicHubDbSeeder seeder = scope.ServiceProvider.GetRequiredService<ClinicHubDbSeeder>();
    await seeder.SeedAsync();
}

await app.RunAsync();

public partial class Program;
