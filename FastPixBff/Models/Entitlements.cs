namespace FastPixBff.Models;

/// <summary>
/// Conjunto explícito de permissões, limites e benefícios concedidos ao membro.
/// Determinados pelo Tier atual e consumidos por frontend/gateway/API.
/// </summary>
public record Entitlements
{
    public TransactionLimits TransactionLimits { get; init; } = new();
    public Features Features { get; init; } = new();
    public Support Support { get; init; } = new();
}

/// <summary>
/// Limites de transação por Tier.
/// </summary>
public record TransactionLimits
{
    public decimal DailyMaxAmount { get; init; }
    public decimal MonthlyMaxAmount { get; init; }
    public int DailyMaxCount { get; init; }
    public decimal MaxSingleTransaction { get; init; }
}

/// <summary>
/// Features habilitadas por Tier.
/// </summary>
public record Features
{
    public bool InstantPix { get; init; } = true;
    public bool ScheduledPix { get; init; }
    public bool RecurringPix { get; init; }
    public bool QrCodeBatch { get; init; }
    public string WebhookPriority { get; init; } = "normal";
    public int ApiRateLimit { get; init; }
    public bool OpenFinanceAutoRefresh { get; init; }
}

/// <summary>
/// Nível de suporte por Tier.
/// </summary>
public record Support
{
    public string Priority { get; init; } = "normal";
    public string Sla { get; init; } = "24h";
}
