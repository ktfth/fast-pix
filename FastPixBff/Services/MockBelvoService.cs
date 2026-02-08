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
    
    public Task<ScoreContextual> GetContextualScoreAsync(string linkId, CancellationToken ct = default)
    {
        // Mock: gerar score baseado em hash do linkId
        var availableAmount = CalculateAvailableAmount(linkId);
        var score = CalculateSimpleScore(availableAmount);
        var confidence = CalculateConfidence(availableAmount);
        var now = DateTime.UtcNow;
        
        var contextualScore = new ScoreContextual
        {
            Value = score,
            Confidence = confidence,
            CalculatedAt = now,
            ExpiresAt = now.AddDays(30),
            Source = "belvo-mock"
        };
        
        return Task.FromResult(contextualScore);
    }
    
    private static decimal CalculateSimpleScore(decimal availableBalance)
    {
        return availableBalance switch
        {
            >= 100000m => 90m,
            >= 50000m => 80m,
            >= 20000m => 70m,
            >= 10000m => 60m,
            >= 5000m => 50m,
            >= 2000m => 40m,
            >= 1000m => 30m,
            _ => 20m
        };
    }
    
    private static decimal CalculateConfidence(decimal availableBalance)
    {
        return availableBalance switch
        {
            >= 10000m => 0.95m,
            >= 5000m => 0.90m,
            >= 2000m => 0.85m,
            >= 1000m => 0.80m,
            >= 500m => 0.75m,
            _ => 0.70m
        };
    }
}
