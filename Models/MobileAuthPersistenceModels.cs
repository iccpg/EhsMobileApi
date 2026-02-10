namespace EhsMobileApi.Models;

public class MobileRefreshToken
{
    public Guid id { get; set; }
    public long account_id { get; set; }
    public long employee_id { get; set; }
    public long app_role_id { get; set; }
    public string role_name { get; set; } = string.Empty;
    public string group_code { get; set; } = string.Empty;
    public long company_id { get; set; }
    public string token_hash { get; set; } = string.Empty;
    public DateTime expires_at { get; set; }
    public DateTime? revoked_at { get; set; }
    public string? device_info { get; set; }
    public string? ip_address { get; set; }
    public DateTime created_at { get; set; }
}

public class MobileSession
{
    public Guid id { get; set; }
    public long account_id { get; set; }
    public long employee_id { get; set; }
    public string session_token_hash { get; set; } = string.Empty;
    public DateTime issued_at { get; set; }
    public DateTime expires_at { get; set; }
    public DateTime? revoked_at { get; set; }
    public string? device_id { get; set; }
    public string? device_model { get; set; }
    public string? device_os_version { get; set; }
    public string? ip_address { get; set; }
    public string? network_type { get; set; }
}

