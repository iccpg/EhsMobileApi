using System.Net.Http.Headers;
using System.Net.Http.Json;
using EhsMobileApi.Interfaces;
using EhsMobileApi.Models;

namespace EhsMobileApi.Services;

public class SsoAuthClient : ISsoAuthClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<SsoAuthClient> _logger;
    private readonly string _apiKey;
    private readonly string _appName;

    public SsoAuthClient(HttpClient httpClient, ILogger<SsoAuthClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;

        _apiKey = Environment.GetEnvironmentVariable("SSO_API_KEY")
                  ?? throw new InvalidOperationException("SSO_API_KEY environment variable is required.");

        _appName = Environment.GetEnvironmentVariable("EHS_MOBILE_APP_NAME")
                   ?? "EhsMobile";
    }

    public async Task<MobileUserProfile?> LoginAsync(SsoLoginRequest request, CancellationToken cancellationToken = default)
    {
        // Enrich request with app_name if not provided
        request.app_name = string.IsNullOrWhiteSpace(request.app_name) ? _appName : request.app_name;

        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, "api/Auth/login/mobile");
        httpRequest.Headers.Add("Api-Key", _apiKey);
        httpRequest.Content = JsonContent.Create(request);

        try
        {
            var response = await _httpClient.SendAsync(httpRequest, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("SSO login failed with status code {StatusCode}", response.StatusCode);
                return null;
            }

            // Expect SSO to return a MobileUserProfile JSON payload for EHS mobile
            var userProfile = await response.Content.ReadFromJsonAsync<MobileUserProfile>(cancellationToken: cancellationToken);
            return userProfile;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calling SSO API for mobile login");
            throw;
        }
    }
}

