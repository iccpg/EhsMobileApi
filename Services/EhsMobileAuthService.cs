using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using EhsMobileApi.Interfaces;
using EhsMobileApi.Models;
using Microsoft.IdentityModel.Tokens;

namespace EhsMobileApi.Services;

public class EhsMobileAuthService : IEhsMobileAuthService
{
    private readonly ISsoAuthClient _ssoAuthClient;
    private readonly IMobileRefreshTokenRepository _refreshTokenRepository;
    private readonly IMobileSessionRepository _sessionRepository;
    private readonly ILogger<EhsMobileAuthService> _logger;

    public EhsMobileAuthService(
        ISsoAuthClient ssoAuthClient,
        IMobileRefreshTokenRepository refreshTokenRepository,
        IMobileSessionRepository sessionRepository,
        ILogger<EhsMobileAuthService> logger)
    {
        _ssoAuthClient = ssoAuthClient;
        _refreshTokenRepository = refreshTokenRepository;
        _sessionRepository = sessionRepository;
        _logger = logger;
    }

    public async Task<LoginResponse?> LoginAsync(LoginRequest request, string? ipAddress = null, string? deviceInfo = null)
    {
        var ssoRequest = new SsoLoginRequest
        {
            username = request.username.Trim(),
            password = request.password.Trim(),
            ip = string.IsNullOrWhiteSpace(ipAddress) ? "127.0.0.1" : ipAddress
        };

        var userProfile = await _ssoAuthClient.LoginAsync(ssoRequest);
        if (userProfile == null || userProfile.account_id <= 0)
        {
            _logger.LogWarning("Login failed for username {Username}: SSO rejected credentials", request.username);
            return null;
        }

        var accessToken = GenerateJwtToken(userProfile);
        var refreshToken = await GenerateRefreshTokenAsync(userProfile, ipAddress, deviceInfo);

        var dutyHours = GetDutyPeriodHours(userProfile.role_name);
        var session = new MobileSession
        {
            id = Guid.NewGuid(),
            account_id = userProfile.account_id,
            employee_id = userProfile.employee_id,
            session_token_hash = HashToken(accessToken),
            issued_at = DateTime.UtcNow,
            expires_at = DateTime.UtcNow.AddHours(dutyHours),
            revoked_at = null,
            device_id = request.device_id,
            device_model = request.device_model,
            device_os_version = request.device_os_version,
            ip_address = ipAddress,
            network_type = request.network_type
        };

        await _sessionRepository.CreateSessionAsync(session);

        return new LoginResponse
        {
            access_token = accessToken,
            refresh_token = refreshToken,
            user = userProfile
        };
    }

    public async Task<LoginResponse?> RefreshTokenAsync(string refreshToken, string? ipAddress = null)
    {
        var tokenHash = HashToken(refreshToken);
        var tokenRecord = await _refreshTokenRepository.GetByTokenHashAsync(tokenHash);

        if (tokenRecord == null)
        {
            _logger.LogWarning("Token refresh failed: Invalid or expired refresh token");
            return null;
        }

        await _refreshTokenRepository.RevokeTokenAsync(tokenRecord.id);

        var profile = new MobileUserProfile
        {
            account_id = tokenRecord.account_id,
            employee_id = tokenRecord.employee_id,
            app_role_id = tokenRecord.app_role_id,
            role_name = tokenRecord.role_name,
            group_code = tokenRecord.group_code,
            company_id = tokenRecord.company_id
        };

        var newAccessToken = GenerateJwtToken(profile);
        var newRefreshToken = await GenerateRefreshTokenAsync(profile, ipAddress, null);

        return new LoginResponse
        {
            access_token = newAccessToken,
            refresh_token = newRefreshToken,
            user = profile
        };
    }

    public async Task<bool> LogoutAsync(long accountId, string? ipAddress = null)
    {
        try
        {
            var activeSession = await _sessionRepository.GetActiveSessionByAccountIdAsync(accountId);
            if (activeSession != null)
            {
                await _sessionRepository.RevokeSessionAsync(activeSession.id);
            }

            await _refreshTokenRepository.RevokeAllUserTokensAsync(accountId);
            _logger.LogInformation("User logged out successfully: account_id={AccountId}", accountId);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error logging out account_id={AccountId}", accountId);
            return false;
        }
    }

    public async Task<bool> LogoutBySessionIdAsync(Guid sessionId, string? ipAddress = null)
    {
        try
        {
            var session = await _sessionRepository.GetSessionByIdAsync(sessionId);
            if (session != null)
            {
                await _sessionRepository.RevokeSessionAsync(sessionId);
                await _refreshTokenRepository.RevokeAllUserTokensAsync(session.account_id);
                _logger.LogInformation("Session revoked successfully: session_id={SessionId}, account_id={AccountId}", sessionId, session.account_id);
                return true;
            }

            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error revoking session_id={SessionId}", sessionId);
            return false;
        }
    }

    public async Task<int> AutoLogoutExpiredSessionsAsync()
    {
        try
        {
            var expiredSessions = await _sessionRepository.GetExpiredSessionsAsync();
            var count = 0;

            foreach (var session in expiredSessions)
            {
                await _sessionRepository.RevokeSessionAsync(session.id);
                await _refreshTokenRepository.RevokeAllUserTokensAsync(session.account_id);
                count++;

                _logger.LogInformation(
                    "Auto-logged out expired session: session_id={SessionId}, account_id={AccountId}, expired_at={ExpiredAt}",
                    session.id, session.account_id, session.expires_at);
            }

            if (count > 0)
            {
                _logger.LogInformation("Auto-logout completed: {Count} sessions expired and revoked", count);
            }

            return count;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in auto-logout of expired sessions");
            return 0;
        }
    }

    private string GenerateJwtToken(MobileUserProfile user)
    {
        var secretKey = Environment.GetEnvironmentVariable("JWT_SECRET_KEY")
            ?? throw new InvalidOperationException("JWT_SECRET_KEY environment variable is required.");
        var issuer = Environment.GetEnvironmentVariable("JWT_ISSUER")
            ?? throw new InvalidOperationException("JWT_ISSUER environment variable is required.");
        var audience = Environment.GetEnvironmentVariable("JWT_AUDIENCE")
            ?? throw new InvalidOperationException("JWT_AUDIENCE environment variable is required.");

        var expiryMinutesStr = Environment.GetEnvironmentVariable("JWT_ACCESS_TOKEN_EXPIRY_MINUTES")
            ?? throw new InvalidOperationException("JWT_ACCESS_TOKEN_EXPIRY_MINUTES environment variable is required.");

        if (!int.TryParse(expiryMinutesStr, out var expiryMinutes))
        {
            throw new InvalidOperationException("JWT_ACCESS_TOKEN_EXPIRY_MINUTES must be a valid integer.");
        }

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new Claim("account_id", user.account_id.ToString()),
            new Claim("employee_id", user.employee_id.ToString()),
            new Claim("app_role_id", user.app_role_id.ToString()),
            new Claim("role_name", user.role_name ?? string.Empty),
            new Claim("group_code", user.group_code ?? string.Empty),
            new Claim("company_id", user.company_id.ToString())
        };

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(expiryMinutes),
            signingCredentials: credentials
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private async Task<string> GenerateRefreshTokenAsync(MobileUserProfile user, string? ipAddress, string? deviceInfo)
    {
        var randomBytes = new byte[32];
        using var rng = RandomNumberGenerator.Create();
        rng.GetBytes(randomBytes);
        var refreshToken = Convert.ToBase64String(randomBytes);
        var tokenHash = HashToken(refreshToken);

        var expiryDaysStr = Environment.GetEnvironmentVariable("JWT_REFRESH_TOKEN_EXPIRY_DAYS")
                           ?? throw new InvalidOperationException("JWT_REFRESH_TOKEN_EXPIRY_DAYS environment variable is required.");

        if (!int.TryParse(expiryDaysStr, out var expiryDays))
        {
            throw new InvalidOperationException("JWT_REFRESH_TOKEN_EXPIRY_DAYS must be a valid integer.");
        }

        var expiresAt = DateTime.UtcNow.AddDays(expiryDays);

        var tokenRecord = new MobileRefreshToken
        {
            id = Guid.NewGuid(),
            account_id = user.account_id,
            employee_id = user.employee_id,
            app_role_id = user.app_role_id,
            role_name = user.role_name,
            group_code = user.group_code,
            company_id = user.company_id,
            token_hash = tokenHash,
            expires_at = expiresAt,
            device_info = deviceInfo,
            ip_address = ipAddress,
            created_at = DateTime.UtcNow
        };

        await _refreshTokenRepository.CreateRefreshTokenAsync(tokenRecord);
        return refreshToken;
    }

    private int GetDutyPeriodHours(string? roleName)
    {
        var defaultHoursStr = Environment.GetEnvironmentVariable("DUTY_PERIOD_HOURS_DEFAULT") ?? "8";
        return int.TryParse(defaultHoursStr, out var hours) ? hours : 8;
    }

    private string HashToken(string token)
    {
        using var sha256 = SHA256.Create();
        var hashBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(token));
        return Convert.ToBase64String(hashBytes);
    }
}

