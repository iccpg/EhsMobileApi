namespace EhsMobileApi.Models;

/// <summary>
/// Request shape expected by the central SSO API for mobile login.
/// Mirrors the HRMS mobile SSO request but is scoped to EHS mobile.
/// </summary>
public class SsoLoginRequest
{
    public string username { get; set; } = string.Empty;
    public string password { get; set; } = string.Empty;
    public string ip { get; set; } = "127.0.0.1";
    public string app_name { get; set; } = string.Empty;
}

/// <summary>
/// SSO login response model used by EhsMobileApi after deserialization.
/// This is essentially the subset of account + role + employee data needed by mobile.
/// </summary>
public class SsoLoginResult
{
    public MobileUserProfile user { get; set; } = new();
}

