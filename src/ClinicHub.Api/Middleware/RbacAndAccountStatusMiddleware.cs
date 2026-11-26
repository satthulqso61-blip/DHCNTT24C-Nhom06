using System.Diagnostics;
using ClinicHub.Application.Common.Interfaces;
using ClinicHub.Domain.Entities;
using ClinicHub.Domain.Enums;
using Microsoft.AspNetCore.Mvc;

namespace ClinicHub.Api.Middleware;

/// <summary>
/// Enforces real-time account status and RBAC path boundary checks for authenticated requests.
/// </summary>
public sealed class RbacAndAccountStatusMiddleware
{
    private readonly RequestDelegate _next;

    public RbacAndAccountStatusMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, IUserRepository userRepository)
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            string? rawUserId = context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
                ?? context.User.FindFirst("sub")?.Value;

            if (!long.TryParse(rawUserId, out long userId))
            {
                await WriteProblemAsync(
                    context,
                    StatusCodes.Status401Unauthorized,
                    "auth.invalid_token",
                    "Invalid authentication token.");
                return;
            }

            User? user = await userRepository.GetByIdAsync(userId, context.RequestAborted);
            if (user is null)
            {
                await WriteProblemAsync(
                    context,
                    StatusCodes.Status401Unauthorized,
                    "auth.user_not_found",
                    "User account does not exist.");
                return;
            }

            if (user.Status == UserStatus.LOCKED)
            {
                await WriteProblemAsync(
                    context,
                    StatusCodes.Status403Forbidden,
                    "auth.account_locked",
                    "Your account has been locked by an administrator.");
                return;
            }

            PathString path = context.Request.Path;
            if (path.StartsWithSegments("/api/admin") && user.Role != UserRole.ADMIN)
            {
                await WriteProblemAsync(
                    context,
                    StatusCodes.Status403Forbidden,
                    "auth.forbidden",
                    "Administrator role is required to access this resource.");
                return;
            }

            if (path.StartsWithSegments("/api/doctor") && user.Role != UserRole.DOCTOR)
            {
                await WriteProblemAsync(
                    context,
                    StatusCodes.Status403Forbidden,
                    "auth.forbidden",
                    "Doctor role is required to access this resource.");
                return;
            }

            if (path.StartsWithSegments("/api/patient") && user.Role != UserRole.PATIENT)
            {
                await WriteProblemAsync(
                    context,
                    StatusCodes.Status403Forbidden,
                    "auth.forbidden",
                    "Patient role is required to access this resource.");
                return;
            }
        }

        await _next(context);
    }

    private static Task WriteProblemAsync(
        HttpContext context,
        int statusCode,
        string code,
        string detail)
    {
        var problem = new ProblemDetails
        {
            Type = $"https://clinichub.local/errors/{code}",
            Title = statusCode == StatusCodes.Status401Unauthorized ? "Unauthorized" : "Forbidden",
            Status = statusCode,
            Detail = detail,
            Instance = context.Request.Path
        };

        problem.Extensions["code"] = code;
        problem.Extensions["traceId"] = Activity.Current?.Id ?? context.TraceIdentifier;

        context.Response.StatusCode = statusCode;
        return context.Response.WriteAsJsonAsync(problem, context.RequestAborted);
    }
}
