using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FastPixBff.Models;

namespace FastPixBff.Services;

public interface IOpenFinanceService
{
    Task<OpenFinanceCapacityResponse> ValidateCapacityAsync(OpenFinanceCapacityRequest request, CancellationToken ct = default);
}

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

    private static decimal SumArray(JsonElement array)
    {
        decimal total = 0m;
        foreach (var item in array.EnumerateArray())
            total += ExtractBalance(item);
        return total;
    }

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

    private static bool TryGetDecimal(JsonElement element, string property, out decimal value)
    {
        value = 0m;
        if (!element.TryGetProperty(property, out var prop))
            return false;
        return prop.ValueKind == JsonValueKind.Number && prop.TryGetDecimal(out value);
    }
}

public sealed class BelvoException(string message, HttpStatusCode statusCode) : Exception(message)
{
    public HttpStatusCode StatusCode { get; } = statusCode;
}
