using ClinicHub.Application.Features.Users;
using ClinicHub.Domain.Enums;

namespace ClinicHub.Application.Features.Auth;

public sealed record RegisterRequest(
    string FullName,
    string Email,
    string Password,
    string? Phone = null,
    string? Address = null,
    Gender? Gender = null,
    DateOnly? DateOfBirth = null);

public sealed record LoginRequest(
    string Email,
    string Password);

public sealed record RefreshTokenRequest(string? RefreshToken = null);

public sealed record LogoutRequest(string? RefreshToken = null);

public sealed record AuthResponse(
    string AccessToken,
    DateTimeOffset ExpiresAtUtc,
    string RefreshToken,
    UserProfileDto User);
