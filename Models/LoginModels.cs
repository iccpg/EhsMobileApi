namespace EhsMobileApi.Models;

public class LoginRequest
{
    public string username { get; set; } = string.Empty;
    public string password { get; set; } = string.Empty;
    public string? device_id { get; set; }
    public string? device_model { get; set; }
    public string? device_os_version { get; set; }
    public string? network_type { get; set; }
}

public class LoginResponse
{
    public string access_token { get; set; } = string.Empty;
    public string refresh_token { get; set; } = string.Empty;
    public MobileUserProfile user { get; set; } = new();
}

public class RefreshTokenRequest
{
    public string refresh_token { get; set; } = string.Empty;
}

