using ClinicHub.Application.Features.Auth;
using ClinicHub.Application.Features.Scheduling;
using ClinicHub.Application.Features.Users;
using ClinicHub.Application.Features.Visits;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace ClinicHub.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<ISchedulingService, SchedulingService>();
        services.AddScoped<IVisitService, VisitService>();
        return services;
    }
}
