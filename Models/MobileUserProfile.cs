namespace EhsMobileApi.Models;

/// <summary>
/// Full user profile as returned from SSO / HRMS side,
/// used server-side and optionally sent to the mobile app for display only.
/// </summary>
public class MobileUserProfile
{
    public long account_id { get; set; }
    public long employee_id { get; set; }
    public long company_id { get; set; }
    public long department_id { get; set; }
    public long designation_id { get; set; }
    public string employee_name { get; set; } = string.Empty;
    public string designation_name { get; set; } = string.Empty;
    public string department_name { get; set; } = string.Empty;
    public string company_name { get; set; } = string.Empty;
    public string company_logo { get; set; } = "NA";
    public string logo_width { get; set; } = "NA";
    public long app_role_id { get; set; }
    public string role_name { get; set; } = string.Empty;
    public string group_code { get; set; } = string.Empty;
    public string email_id { get; set; } = string.Empty;
    public long mobile { get; set; }
}

