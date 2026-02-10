using EhsMobileApi.Interfaces;
using EhsMobileApi.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EhsMobileApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IEhsMobileAuthService _authService;
    private readonly ILogger<AuthController> _logger;

    public AuthController(IEhsMobileAuthService authService, ILogger<AuthController> logger)
    {
        _authService = authService;
        _logger = logger;
    }

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.username) || string.IsNullOrWhiteSpace(request.password))
        {
            return BadRequest(ApiResponse.Error<LoginResponse>("Username and password are required"));
        }

        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        var userAgent = Request.Headers["User-Agent"].FirstOrDefault();

        var result = await _authService.LoginAsync(request, ip, userAgent);
        if (result == null)
        {
            return Unauthorized(ApiResponse.Error<LoginResponse>("Invalid username or password"));
        }

        return Ok(ApiResponse.Success(result, "Login successful"));
    }

    [AllowAnonymous]
    [HttpPost("refresh-token")]
    public async Task<IActionResult> RefreshToken([FromBody] RefreshTokenRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.refresh_token))
        {
            return BadRequest(ApiResponse.Error<LoginResponse>("Refresh token is required"));
        }

        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();

        var result = await _authService.RefreshTokenAsync(request.refresh_token, ip);
        if (result == null)
        {
            return Unauthorized(ApiResponse.Error<LoginResponse>("Invalid or expired refresh token"));
        }

        return Ok(ApiResponse.Success(result, "Token refreshed successfully"));
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        var accountIdClaim = User.FindFirst("account_id")?.Value;
        if (string.IsNullOrWhiteSpace(accountIdClaim) || !long.TryParse(accountIdClaim, out var accountId))
        {
            return Unauthorized(ApiResponse.Error<object>("Invalid user context"));
        }

        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        var success = await _authService.LogoutAsync(accountId, ip);

        if (!success)
        {
            return StatusCode(StatusCodes.Status500InternalServerError,
                ApiResponse.Error<object>("Failed to logout user"));
        }

        return Ok(ApiResponse.Success<object>(null!, "Logout successful"));
    }
}

using System.Security.Claims;
using EhsMobileApi.Interfaces;
using EhsMobileApi.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EhsMobileApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IEhsMobileAuthService _authService;
    private readonly ILogger<AuthController> _logger;

    public AuthController(IEhsMobileAuthService authService, ILogger<AuthController> logger)
    {
        _authService = authService;
        _logger = logger;
    }

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.username) || string.IsNullOrWhiteSpace(request.password))
        {
            return BadRequest(ApiResponse.Error<LoginResponse>("Username and password are required"));
        }

        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        var userAgent = Request.Headers["User-Agent"].FirstOrDefault();

        var result = await _authService.LoginAsync(request, ip, userAgent);
        if (result == null)
        {
            return Unauthorized(ApiResponse.Error<LoginResponse>("Invalid username or password"));
        }

        return Ok(ApiResponse.Success(result, "Login successful"));
    }

    [AllowAnonymous]
    [HttpPost("refresh-token")]
    public async Task<IActionResult> RefreshToken([FromBody] RefreshTokenRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.refresh_token))
        {
            return BadRequest(ApiResponse.Error<LoginResponse>("Refresh token is required"));
        }

        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();

        var result = await _authService.RefreshTokenAsync(request.refresh_token, ip);
        if (result == null)
        {
            return Unauthorized(ApiResponse.Error<LoginResponse>("Invalid or expired refresh token"));
        }

        return Ok(ApiResponse.Success(result, "Token refreshed successfully"));
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        var accountIdClaim = User.FindFirst("account_id")?.Value;
        if (string.IsNullOrWhiteSpace(accountIdClaim) || !long.TryParse(accountIdClaim, out var accountId))
        {
            return Unauthorized(ApiResponse.Error<object>("Invalid user context"));
        }

        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        var success = await _authService.LogoutAsync(accountId, ip);

        if (!success)
        {
            return StatusCode(StatusCodes.Status500InternalServerError,
                ApiResponse.Error<object>("Failed to logout user"));
        }

        return Ok(ApiResponse.Success<object>(null!, "Logout successful"));
    }
}

