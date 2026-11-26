using System.Security.Claims;

namespace ClinicHub.Api.Extensions;

internal static class ClaimsPrincipalExtensions
{
    public static long GetRequiredUserId(this ClaimsPrincipal principal)
    {
        string? rawId = principal.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? principal.FindFirstValue("sub");

        if (!long.TryParse(rawId, out long userId))
        {
            throw new UnauthorizedAccessException("Authenticated user id claim is missing or invalid.");
        }

        return userId;
    }
}
