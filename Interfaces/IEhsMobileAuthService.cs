using EhsMobileApi.Models;

namespace EhsMobileApi.Interfaces;

public interface IEhsMobileAuthService
{
    Task<LoginResponse?> LoginAsync(LoginRequest request, string? ipAddress = null, string? deviceInfo = null);
    Task<LoginResponse?> RefreshTokenAsync(string refreshToken, string? ipAddress = null);
    Task<bool> LogoutAsync(long accountId, string? ipAddress = null);
    Task<bool> LogoutBySessionIdAsync(Guid sessionId, string? ipAddress = null);
    Task<int> AutoLogoutExpiredSessionsAsync();
}

