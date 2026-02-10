using EhsMobileApi.Interfaces;

namespace EhsMobileApi.Services;

public class MobileAutoLogoutService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<MobileAutoLogoutService> _logger;

    public MobileAutoLogoutService(IServiceProvider serviceProvider, ILogger<MobileAutoLogoutService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var intervalSecondsStr = Environment.GetEnvironmentVariable("AUTO_LOGOUT_INTERVAL_SECONDS") ?? "300";
        var intervalSeconds = int.TryParse(intervalSecondsStr, out var s) ? s : 300;
        var delay = TimeSpan.FromSeconds(intervalSeconds);

        _logger.LogInformation("MobileAutoLogoutService started with interval {IntervalSeconds} seconds", intervalSeconds);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var authService = scope.ServiceProvider.GetRequiredService<IEhsMobileAuthService>();
                var count = await authService.AutoLogoutExpiredSessionsAsync();

                if (count > 0)
                {
                    _logger.LogInformation("Auto-logout processed {Count} expired sessions", count);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error running MobileAutoLogoutService");
            }

            try
            {
                await Task.Delay(delay, stoppingToken);
            }
            catch (TaskCanceledException)
            {
                break;
            }
        }

        _logger.LogInformation("MobileAutoLogoutService stopping");
    }
}

