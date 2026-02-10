using EhsMobileApi.Models;

namespace EhsMobileApi.Interfaces;

public interface IMobileRefreshTokenRepository
{
    Task<MobileRefreshToken?> GetByTokenHashAsync(string tokenHash);
    Task CreateRefreshTokenAsync(MobileRefreshToken refreshToken);
    Task RevokeTokenAsync(Guid tokenId);
    Task RevokeTokenByHashAsync(string tokenHash);
    Task RevokeAllUserTokensAsync(long accountId);
}

public interface IMobileSessionRepository
{
    Task CreateSessionAsync(MobileSession session);
    Task<MobileSession?> GetActiveSessionByAccountIdAsync(long accountId);
    Task<MobileSession?> GetSessionByIdAsync(Guid sessionId);
    Task RevokeSessionAsync(Guid sessionId);
    Task RevokeAllUserSessionsAsync(long accountId);
    Task<List<MobileSession>> GetExpiredSessionsAsync();
}

