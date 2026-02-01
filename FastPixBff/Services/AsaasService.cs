using System.Net;
using System.Net.Http.Json;
using FastPixBff.Models;

namespace FastPixBff.Services;

public interface IAsaasService
{
    string WebhookToken { get; }
    Task<AsaasCustomerResponse> CreateCustomerAsync(AsaasCustomerRequest request, CancellationToken ct = default);
    Task<AsaasPaymentResponse> CreatePaymentAsync(AsaasPaymentRequest request, CancellationToken ct = default);
    Task<AsaasPaymentResponse> GetPaymentAsync(string paymentId, CancellationToken ct = default);
    Task<AsaasPixQrCodeResponse> GetPixQrCodeAsync(string paymentId, CancellationToken ct = default);
}

public sealed class AsaasService(HttpClient http, IConfiguration config) : IAsaasService
{
    public string WebhookToken => config["Asaas:WebhookToken"] ?? "";

    public async Task<AsaasCustomerResponse> CreateCustomerAsync(AsaasCustomerRequest request, CancellationToken ct = default)
    {
        using var response = await http.PostAsJsonAsync("customers", request, AppJsonContext.Default.AsaasCustomerRequest, ct).ConfigureAwait(false);
        return await ReadAsync<AsaasCustomerResponse>(response, ct).ConfigureAwait(false);
    }

    public async Task<AsaasPaymentResponse> CreatePaymentAsync(AsaasPaymentRequest request, CancellationToken ct = default)
    {
        using var response = await http.PostAsJsonAsync("payments", request, AppJsonContext.Default.AsaasPaymentRequest, ct).ConfigureAwait(false);
        return await ReadAsync<AsaasPaymentResponse>(response, ct).ConfigureAwait(false);
    }

    public async Task<AsaasPaymentResponse> GetPaymentAsync(string paymentId, CancellationToken ct = default)
    {
        using var response = await http.GetAsync($"payments/{paymentId}", ct).ConfigureAwait(false);
        return await ReadAsync<AsaasPaymentResponse>(response, ct).ConfigureAwait(false);
    }

    public async Task<AsaasPixQrCodeResponse> GetPixQrCodeAsync(string paymentId, CancellationToken ct = default)
    {
        using var response = await http.GetAsync($"payments/{paymentId}/pixQrCode", ct).ConfigureAwait(false);
        return await ReadAsync<AsaasPixQrCodeResponse>(response, ct).ConfigureAwait(false);
    }

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response, CancellationToken ct) where T : class
    {
        if (response.IsSuccessStatusCode)
        {
            return await response.Content.ReadFromJsonAsync<T>(ct).ConfigureAwait(false)
                ?? throw new AsaasException("Resposta vazia", response.StatusCode);
        }

        var error = await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
        throw new AsaasException(error, response.StatusCode);
    }
}

public sealed class AsaasException(string message, HttpStatusCode statusCode) : Exception(message)
{
    public HttpStatusCode StatusCode { get; } = statusCode;
}
