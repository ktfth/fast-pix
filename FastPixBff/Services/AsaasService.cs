using System.Net;
using System.Net.Http.Json;
using FastPixBff.Models;

namespace FastPixBff.Services;

/// <summary>
/// Interface para integração com a API da Asaas.
/// Fornece métodos para criar clientes, pagamentos e obter QR Codes PIX.
/// </summary>
public interface IAsaasService
{
    /// <summary>
    /// Token do webhook configurado na Asaas para validação de requisições.
    /// </summary>
    string WebhookToken { get; }

    /// <summary>
    /// Cria um novo cliente (customer) na Asaas.
    /// </summary>
    /// <param name="request">Dados do cliente (nome, CPF/CNPJ, email, telefone).</param>
    /// <param name="ct">Token de cancelamento.</param>
    /// <returns>Resposta com ID do cliente criado.</returns>
    /// <exception cref="AsaasException">Quando ocorre erro na API da Asaas.</exception>
    Task<AsaasCustomerResponse> CreateCustomerAsync(AsaasCustomerRequest request, CancellationToken ct = default);

    /// <summary>
    /// Cria um novo pagamento (cobrança) na Asaas.
    /// </summary>
    /// <param name="request">Dados do pagamento (valor, cliente, forma de pagamento, etc).</param>
    /// <param name="ct">Token de cancelamento.</param>
    /// <returns>Resposta com ID do pagamento e dados da cobrança.</returns>
    /// <exception cref="AsaasException">Quando ocorre erro na API da Asaas.</exception>
    Task<AsaasPaymentResponse> CreatePaymentAsync(AsaasPaymentRequest request, CancellationToken ct = default);

    /// <summary>
    /// Busca informações de um pagamento existente.
    /// </summary>
    /// <param name="paymentId">ID do pagamento na Asaas.</param>
    /// <param name="ct">Token de cancelamento.</param>
    /// <returns>Dados atualizados do pagamento.</returns>
    /// <exception cref="AsaasException">Quando ocorre erro na API da Asaas.</exception>
    Task<AsaasPaymentResponse> GetPaymentAsync(string paymentId, CancellationToken ct = default);

    /// <summary>
    /// Obtém o QR Code PIX de um pagamento.
    /// </summary>
    /// <param name="paymentId">ID do pagamento na Asaas.</param>
    /// <param name="ct">Token de cancelamento.</param>
    /// <returns>QR Code e payload PIX (copia e cola).</returns>
    /// <exception cref="AsaasException">Quando ocorre erro na API da Asaas.</exception>
    Task<AsaasPixQrCodeResponse> GetPixQrCodeAsync(string paymentId, CancellationToken ct = default);
}

/// <summary>
/// Implementação do serviço de integração com a API da Asaas.
/// Utiliza HttpClient configurado com autenticação e base URL.
/// </summary>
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

    /// <summary>
    /// Lê e deserializa a resposta HTTP da API Asaas.
    /// </summary>
    /// <typeparam name="T">Tipo da resposta esperada.</typeparam>
    /// <param name="response">Resposta HTTP.</param>
    /// <param name="ct">Token de cancelamento.</param>
    /// <returns>Objeto deserializado.</returns>
    /// <exception cref="AsaasException">Quando ocorre erro HTTP ou resposta vazia.</exception>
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

/// <summary>
/// Exceção lançada quando ocorre erro na comunicação com a API da Asaas.
/// </summary>
public sealed class AsaasException(string message, HttpStatusCode statusCode) : Exception(message)
{
    /// <summary>
    /// Código de status HTTP retornado pela API.
    /// </summary>
    public HttpStatusCode StatusCode { get; } = statusCode;
}
