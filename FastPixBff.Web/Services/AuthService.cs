using System.Net.Http.Json;
using FastPixBff.Web.Auth;
using FastPixBff.Web.Models;
using Microsoft.AspNetCore.Components;

namespace FastPixBff.Web.Services;

public sealed class AuthService
{
    private readonly HttpClient _httpClient;
    private readonly TokenStorageService _tokenStorage;
    private readonly NavigationManager _navigation;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        IHttpClientFactory httpClientFactory,
        TokenStorageService tokenStorage,
        NavigationManager navigation,
        ILogger<AuthService> logger)
    {
        _httpClient = httpClientFactory.CreateClient();
        _tokenStorage = tokenStorage;
        _navigation = navigation;
        _logger = logger;
        _httpClient.BaseAddress = new Uri(_navigation.BaseUri);
    }

    public async Task<(bool Success, string? Error)> LoginAsync(string clientId, string clientSecret)
    {
        _logger.LogInformation("Iniciando login para ClientId: {ClientId}", clientId);
        
        try
        {
            var response = await _httpClient.PostAsJsonAsync("/auth/login", new
            {
                clientId,
                clientSecret
            });

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Login falhou com status: {StatusCode}", response.StatusCode);
                return (false, "Credenciais invalidas");
            }

            var tokenResponse = await response.Content.ReadFromJsonAsync<TokenResponse>();
            if (tokenResponse == null)
            {
                _logger.LogError("TokenResponse é null");
                return (false, "Resposta invalida do servidor");
            }

            _logger.LogInformation("Login bem-sucedido, salvando token");
            
            // Salva token no LocalStorage para usar com API externa
            await _tokenStorage.SetTokenAsync(tokenResponse.AccessToken, tokenResponse.ExpiresIn);

            _logger.LogInformation("Login concluído com sucesso");
            return (true, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro durante login");
            return (false, $"Erro ao conectar: {ex.Message}");
        }
    }

    public async Task LogoutAsync()
    {
        try
        {
            await _httpClient.PostAsync("/auth/logout", null);
        }
        catch
        {
            // Ignora erros no logout
        }
        
        await _tokenStorage.ClearTokenAsync();
        _navigation.NavigateTo("/login", forceLoad: true);
    }
}

