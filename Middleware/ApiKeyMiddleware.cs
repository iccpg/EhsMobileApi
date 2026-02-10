namespace EhsMobileApi.Middleware;

public class ApiKeyMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ApiKeyMiddleware> _logger;
    private const string API_KEY_HEADER_NAME = "EHS_MOBILE_API_KEY";

    public ApiKeyMiddleware(
        RequestDelegate next,
        ILogger<ApiKeyMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (IsPublicEndpoint(context.Request.Path))
        {
            await _next(context);
            return;
        }

        var apiKey = context.Request.Headers[API_KEY_HEADER_NAME].FirstOrDefault();

        if (string.IsNullOrEmpty(apiKey))
        {
            _logger.LogWarning("API call rejected: Missing {Header} header from {IP}",
                API_KEY_HEADER_NAME,
                context.Connection.RemoteIpAddress?.ToString());

            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsJsonAsync(new
            {
                success = false,
                message = $"{API_KEY_HEADER_NAME} header is required",
                timestamp = DateTime.UtcNow
            });
            return;
        }

        var expectedApiKey = Environment.GetEnvironmentVariable("EHS_MOBILE_API_KEY")
            ?? throw new InvalidOperationException("EHS_MOBILE_API_KEY environment variable is required.");

        if (!string.Equals(apiKey, expectedApiKey, StringComparison.Ordinal))
        {
            _logger.LogWarning("API call rejected: Invalid {Header} from {IP}",
                API_KEY_HEADER_NAME,
                context.Connection.RemoteIpAddress?.ToString());

            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsJsonAsync(new
            {
                success = false,
                message = $"Invalid {API_KEY_HEADER_NAME}",
                timestamp = DateTime.UtcNow
            });
            return;
        }

        await _next(context);
    }

    private bool IsPublicEndpoint(PathString path)
    {
        var publicPaths = new[]
        {
            "/api/auth/login",
            "/api/auth/refresh-token",
            "/swagger",
            "/health",
            "/favicon.ico"
        };

        if (path.StartsWithSegments("/swagger", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return publicPaths.Any(p => path.StartsWithSegments(p, StringComparison.OrdinalIgnoreCase));
    }
}

