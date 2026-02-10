using EhsMobileApi.Interfaces;
using EhsMobileApi.Models;

namespace EhsMobileApi.Repositories;

public class MobileRefreshTokenRepository : IMobileRefreshTokenRepository
{
    private readonly IDatabaseContext _dbContext;
    private readonly ILogger<MobileRefreshTokenRepository> _logger;

    public MobileRefreshTokenRepository(IDatabaseContext dbContext, ILogger<MobileRefreshTokenRepository> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task<MobileRefreshToken?> GetByTokenHashAsync(string tokenHash)
    {
        try
        {
            return await _dbContext.QueryFirstOrDefaultAsync<MobileRefreshToken>(
                @"SELECT * FROM ehs_mobile_refresh_tokens 
                  WHERE token_hash = @tokenHash AND revoked_at IS NULL AND expires_at > @now",
                new { tokenHash, now = DateTime.UtcNow });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting refresh token by hash");
            throw;
        }
    }

    public async Task CreateRefreshTokenAsync(MobileRefreshToken refreshToken)
    {
        try
        {
            await _dbContext.ExecuteAsync(
                @"INSERT INTO ehs_mobile_refresh_tokens (
                    id, account_id, employee_id, app_role_id, role_name, group_code, company_id,
                    token_hash, expires_at, device_info, ip_address, created_at
                  )
                  VALUES (
                    @id, @account_id, @employee_id, @app_role_id, @role_name, @group_code, @company_id,
                    @token_hash, @expires_at, @device_info, @ip_address::inet, @created_at
                  )",
                refreshToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating refresh token for account: {AccountId}", refreshToken.account_id);
            throw;
        }
    }

    public async Task RevokeTokenAsync(Guid tokenId)
    {
        try
        {
            await _dbContext.ExecuteAsync(
                "UPDATE ehs_mobile_refresh_tokens SET revoked_at = @now WHERE id = @id",
                new { now = DateTime.UtcNow, id = tokenId });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error revoking refresh token: {TokenId}", tokenId);
            throw;
        }
    }

    public async Task RevokeTokenByHashAsync(string tokenHash)
    {
        try
        {
            await _dbContext.ExecuteAsync(
                "UPDATE ehs_mobile_refresh_tokens SET revoked_at = @now WHERE token_hash = @tokenHash AND revoked_at IS NULL",
                new { now = DateTime.UtcNow, tokenHash });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error revoking refresh token by hash");
            throw;
        }
    }

    public async Task RevokeAllUserTokensAsync(long accountId)
    {
        try
        {
            await _dbContext.ExecuteAsync(
                "UPDATE ehs_mobile_refresh_tokens SET revoked_at = @now WHERE account_id = @accountId AND revoked_at IS NULL",
                new { now = DateTime.UtcNow, accountId });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error revoking all refresh tokens for account: {AccountId}", accountId);
            throw;
        }
    }
}

public class MobileSessionRepository : IMobileSessionRepository
{
    private readonly IDatabaseContext _dbContext;
    private readonly ILogger<MobileSessionRepository> _logger;

    public MobileSessionRepository(IDatabaseContext dbContext, ILogger<MobileSessionRepository> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task CreateSessionAsync(MobileSession session)
    {
        try
        {
            await _dbContext.ExecuteAsync(
                @"INSERT INTO ehs_mobile_sessions (
                    id, account_id, employee_id, session_token_hash, issued_at, expires_at, revoked_at,
                    device_id, device_model, device_os_version, ip_address, network_type
                ) VALUES (
                    @id, @account_id, @employee_id, @session_token_hash, @issued_at, @expires_at, @revoked_at,
                    @device_id, @device_model, @device_os_version, @ip_address, @network_type
                )",
                session);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating session for account: {AccountId}", session.account_id);
            throw;
        }
    }

    public async Task<MobileSession?> GetActiveSessionByAccountIdAsync(long accountId)
    {
        try
        {
            var result = await _dbContext.QueryAsync<MobileSession>(
                @"SELECT * FROM ehs_mobile_sessions 
                  WHERE account_id = @accountId 
                    AND revoked_at IS NULL 
                    AND expires_at > @now
                  ORDER BY issued_at DESC 
                  LIMIT 1",
                new { accountId, now = DateTime.UtcNow });

            return result.FirstOrDefault();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting active session for account: {AccountId}", accountId);
            throw;
        }
    }

    public async Task<MobileSession?> GetSessionByIdAsync(Guid sessionId)
    {
        try
        {
            var result = await _dbContext.QueryAsync<MobileSession>(
                @"SELECT * FROM ehs_mobile_sessions WHERE id = @id",
                new { id = sessionId });

            return result.FirstOrDefault();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting session: {SessionId}", sessionId);
            throw;
        }
    }

    public async Task RevokeSessionAsync(Guid sessionId)
    {
        try
        {
            await _dbContext.ExecuteAsync(
                @"UPDATE ehs_mobile_sessions 
                  SET revoked_at = @revoked_at 
                  WHERE id = @id AND revoked_at IS NULL",
                new { id = sessionId, revoked_at = DateTime.UtcNow });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error revoking session: {SessionId}", sessionId);
            throw;
        }
    }

    public async Task RevokeAllUserSessionsAsync(long accountId)
    {
        try
        {
            await _dbContext.ExecuteAsync(
                @"UPDATE ehs_mobile_sessions 
                  SET revoked_at = @revoked_at 
                  WHERE account_id = @account_id AND revoked_at IS NULL",
                new { account_id = accountId, revoked_at = DateTime.UtcNow });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error revoking all sessions for account: {AccountId}", accountId);
            throw;
        }
    }

    public async Task<List<MobileSession>> GetExpiredSessionsAsync()
    {
        try
        {
            var result = await _dbContext.QueryAsync<MobileSession>(
                @"SELECT * FROM ehs_mobile_sessions 
                  WHERE expires_at <= @now 
                    AND revoked_at IS NULL",
                new { now = DateTime.UtcNow });

            return result.ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting expired sessions");
            throw;
        }
    }
}

