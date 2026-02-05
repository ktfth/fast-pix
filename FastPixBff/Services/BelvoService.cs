using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FastPixBff.Models;

namespace FastPixBff.Services;

/// <summary>
/// Interface para serviço de Open Finance (validação de capacidade financeira).
/// Integra com provedor de Open Banking para verificar saldo agregado.
/// </summary>
public interface IOpenFinanceService
{
    /// <summary>
    /// Valida se um usuário tem capacidade financeira para um valor solicitado.
    /// Consulta saldo agregado através do Open Finance (Belvo) e compara com valor declarado.
    /// </summary>
    /// <param name="request">Dados da validação (linkId, valor solicitado, período).</param>
    /// <param name="ct">Token de cancelamento.</param>
    /// <returns>Resposta com decisão (aprovado/rejeitado) e detalhes do saldo.</returns>
    /// <exception cref="BelvoException">Quando ocorre erro na integração com Belvo.</exception>
    Task<OpenFinanceCapacityResponse> ValidateCapacityAsync(OpenFinanceCapacityRequest request, CancellationToken ct = default);
}

/// <summary>
/// Implementação do serviço Open Finance usando Belvo como provedor.
/// Consulta saldo agregado de contas bancárias para validar capacidade financeira.
/// </summary>
public sealed class BelvoService(HttpClient http, IConfiguration config) : IOpenFinanceService
{
    public async Task<OpenFinanceCapacityResponse> ValidateCapacityAsync(OpenFinanceCapacityRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.LinkId))
            throw new BelvoException("linkId e obrigatorio para consulta Open Finance.", HttpStatusCode.BadRequest);

        var availableAmount = await GetAvailableBalanceAsync(request, ct).ConfigureAwait(false);
        var isSufficient = availableAmount >= request.ClaimedAmount;
        var decision = isSufficient ? "APPROVED" : "REJECTED";

        return new OpenFinanceCapacityResponse(
            decision,
            isSufficient,
            request.ClaimedAmount,
            availableAmount,
            request.Currency ?? "BRL",
            isSufficient
                ? "Saldo agregado suficiente para o valor declarado."
                : "Saldo agregado insuficiente para o valor declarado.",
            "belvo",
            DateTime.UtcNow,
            request.LinkId);
    }

    /// <summary>
    /// Consulta saldo disponível agregado de todas as contas do link.
    /// </summary>
    /// <param name="request">Dados da consulta.</param>
    /// <param name="ct">Token de cancelamento.</param>
    /// <returns>Valor total disponível em todas as contas.</returns>
    /// <exception cref="BelvoException">Quando ocorre erro na API do Belvo.</exception>
    private async Task<decimal> GetAvailableBalanceAsync(OpenFinanceCapacityRequest request, CancellationToken ct)
    {
        var payload = new Dictionary<string, object?>
        {
            ["link"] = request.LinkId
        };

        if (request.FromDate.HasValue)
            payload["date_from"] = request.FromDate.Value.ToString("yyyy-MM-dd");

        if (request.ToDate.HasValue)
            payload["date_to"] = request.ToDate.Value.ToString("yyyy-MM-dd");

        using var response = await http.PostAsJsonAsync("balances", payload, ct).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
            throw new BelvoException(error, response.StatusCode);
        }

        var content = await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(content))
            return 0m;

        using var document = JsonDocument.Parse(content);
        var root = document.RootElement;

        return SumBalances(root);
    }

    /// <summary>
    /// Soma os saldos de um array JSON ou objeto com propriedades results/data.
    /// </summary>
    private static decimal SumBalances(JsonElement root)
    {
        if (root.ValueKind == JsonValueKind.Array)
            return SumArray(root);

        if (root.ValueKind == JsonValueKind.Object)
        {
            if (root.TryGetProperty("results", out var results) && results.ValueKind == JsonValueKind.Array)
                return SumArray(results);
            if (root.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Array)
                return SumArray(data);
        }

        return 0m;
    }

    /// <summary>
    /// Soma saldos de um array JSON iterando cada elemento.
    /// </summary>
    private static decimal SumArray(JsonElement array)
    {
        decimal total = 0m;
        foreach (var item in array.EnumerateArray())
            total += ExtractBalance(item);
        return total;
    }

    /// <summary>
    /// Extrai valor do saldo de um elemento JSON de conta.
    /// Tenta múltiplas propriedades padrão (balance.available, available, current, amount).
    /// </summary>
    private static decimal ExtractBalance(JsonElement item)
    {
        if (item.ValueKind != JsonValueKind.Object)
            return 0m;

        if (item.TryGetProperty("balance", out var balance))
        {
            if (balance.ValueKind == JsonValueKind.Object)
            {
                if (TryGetDecimal(balance, "available", out var value)) return value;
                if (TryGetDecimal(balance, "available_balance", out value)) return value;
                if (TryGetDecimal(balance, "current", out value)) return value;
                if (TryGetDecimal(balance, "amount", out value)) return value;
                if (TryGetDecimal(balance, "balance", out value)) return value;
            }
            if (balance.ValueKind == JsonValueKind.Number && balance.TryGetDecimal(out var numeric))
                return numeric;
        }

        if (TryGetDecimal(item, "available", out var available)) return available;
        if (TryGetDecimal(item, "current", out var current)) return current;
        if (TryGetDecimal(item, "amount", out var amount)) return amount;

        return 0m;
    }

    /// <summary>
    /// Tenta obter um valor decimal de uma propriedade JSON.
    /// </summary>
    private static bool TryGetDecimal(JsonElement element, string property, out decimal value)
    {
        value = 0m;
        if (!element.TryGetProperty(property, out var prop))
            return false;
        return prop.ValueKind == JsonValueKind.Number && prop.TryGetDecimal(out value);
    }
}

/// <summary>
/// Exceção lançada quando ocorre erro na comunicação com a API do Belvo.
/// </summary>
public sealed class BelvoException(string message, HttpStatusCode statusCode) : Exception(message)
{
    /// <summary>
    /// Código de status HTTP retornado pela API.
    /// </summary>
    public HttpStatusCode StatusCode { get; } = statusCode;
}
