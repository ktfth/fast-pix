using FastPixBff.Models;

namespace FastPixBff.Services;

public sealed class MockBelvoService : IOpenFinanceService
{
    public Task<OpenFinanceCapacityResponse> ValidateCapacityAsync(OpenFinanceCapacityRequest request, CancellationToken ct = default)
    {
        var availableAmount = CalculateAvailableAmount(request.DocumentId);
        var isSufficient = availableAmount >= request.ClaimedAmount;
        var decision = isSufficient ? "APPROVED" : "REJECTED";

        var response = new OpenFinanceCapacityResponse(
            decision,
            isSufficient,
            request.ClaimedAmount,
            availableAmount,
            request.Currency ?? "BRL",
            "Mock Open Finance: saldo sintetico derivado do documento informado.",
            "belvo-mock",
            DateTime.UtcNow,
            request.LinkId);

        return Task.FromResult(response);
    }

    private static decimal CalculateAvailableAmount(string documentId)
    {
        if (string.IsNullOrWhiteSpace(documentId))
            return 0m;

        var hash = 0;
        foreach (var ch in documentId)
            hash = (hash * 31 + ch) & 0x7fffffff;

        var baseAmount = 1000 + (hash % 90000); // 1.000 a 90.999
        return baseAmount;
    }
}
