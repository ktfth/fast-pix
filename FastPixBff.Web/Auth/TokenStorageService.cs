using Blazored.LocalStorage;

namespace FastPixBff.Web.Auth;

public sealed class TokenStorageService
{
    private const string TokenKey = "authToken";
    private const string ExpiresAtKey = "authExpiresAt";

    private readonly ILocalStorageService _localStorage;

    public TokenStorageService(ILocalStorageService localStorage)
    {
        _localStorage = localStorage;
    }

    public async Task<string?> GetTokenAsync()
    {
        try
        {
            var expiresAt = await _localStorage.GetItemAsync<DateTime?>(ExpiresAtKey);
            if (expiresAt.HasValue && expiresAt.Value < DateTime.UtcNow)
            {
                await ClearTokenAsync();
                return null;
            }

            return await _localStorage.GetItemAsync<string>(TokenKey);
        }
        catch
        {
            return null;
        }
    }

    public async Task SetTokenAsync(string token, int expiresInSeconds)
    {
        var expiresAt = DateTime.UtcNow.AddSeconds(expiresInSeconds - 60);
        await _localStorage.SetItemAsync(TokenKey, token);
        await _localStorage.SetItemAsync(ExpiresAtKey, expiresAt);
    }

    public async Task ClearTokenAsync()
    {
        await _localStorage.RemoveItemAsync(TokenKey);
        await _localStorage.RemoveItemAsync(ExpiresAtKey);
    }

    public async Task<bool> HasValidTokenAsync()
    {
        var token = await GetTokenAsync();
        return !string.IsNullOrEmpty(token);
    }
}
