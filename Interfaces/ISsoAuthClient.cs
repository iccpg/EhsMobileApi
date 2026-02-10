using EhsMobileApi.Models;

namespace EhsMobileApi.Interfaces;

public interface ISsoAuthClient
{
    Task<MobileUserProfile?> LoginAsync(SsoLoginRequest request, CancellationToken cancellationToken = default);
}

