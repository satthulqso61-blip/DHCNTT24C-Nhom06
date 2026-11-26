using ClinicHub.Domain.Common;

namespace ClinicHub.Application.Features.Auth;

public interface IAuthService
{
    Task<Result<AuthResponse>> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default);
    Task<Result<AuthResponse>> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);
    Task<Result<AuthResponse>> RefreshAsync(string? rawRefreshToken, CancellationToken cancellationToken = default);
    Task<Result> LogoutAsync(long userId, string? rawRefreshToken, CancellationToken cancellationToken = default);
}
