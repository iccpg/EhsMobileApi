namespace EhsMobileApi.Models;

public class ApiResponse<T>
{
    public bool success { get; set; }
    public string message { get; set; } = string.Empty;
    public T? data { get; set; }
    public List<string>? errors { get; set; }
    public DateTime timestamp { get; set; } = DateTime.UtcNow;
}

public class ApiResponse : ApiResponse<object>
{
    public static ApiResponse<T> Success<T>(T data, string message = "Success")
    {
        return new ApiResponse<T>
        {
            success = true,
            message = message,
            data = data
        };
    }

    public static ApiResponse<T> Error<T>(string message, List<string>? errors = null)
    {
        return new ApiResponse<T>
        {
            success = false,
            message = message,
            errors = errors
        };
    }
}

