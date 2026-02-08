using FastPixBff.Entities;

namespace FastPixBff.Models;

/// <summary>
/// Resposta de consulta de estado atual do membership (para o membro).
/// NÃO expõe score numérico, apenas informações semânticas.
/// </summary>
public record MembershipCurrentResponse
{
    /// <summary>
    /// Plano comercial contratado.
    /// </summary>
    public string Plan { get; init; } = string.Empty;
    
    /// <summary>
    /// Status operacional.
    /// </summary>
    public string Status { get; init; } = string.Empty;
    
    /// <summary>
    /// Tier atual (informação semântica).
    /// </summary>
    public TierInfo Tier { get; init; } = new();
    
    /// <summary>
    /// Entitlements atuais.
    /// </summary>
    public Entitlements Entitlements { get; init; } = new();
    
    /// <summary>
    /// Uso atual dos limites.
    /// </summary>
    public CurrentUsage? CurrentUsage { get; init; }
    
    /// <summary>
    /// Validade do Tier atual.
    /// </summary>
    public DateTime ValidUntil { get; init; }
    
    /// <summary>
    /// Próxima reavaliação (aproximada).
    /// </summary>
    public DateTime NextReviewAt { get; init; }
}

/// <summary>
/// Informações semânticas sobre o Tier (não expõe score).
/// </summary>
public record TierInfo
{
    /// <summary>
    /// Código do Tier (A, B, C, Pending).
    /// </summary>
    public string Level { get; init; } = string.Empty;
    
    /// <summary>
    /// Nome semântico do Tier.
    /// </summary>
    public string Name { get; init; } = string.Empty;
    
    /// <summary>
    /// Descrição legível do Tier.
    /// </summary>
    public string Description { get; init; } = string.Empty;
}

/// <summary>
/// Uso atual dos limites de transação.
/// </summary>
public record CurrentUsage
{
    public decimal DailyAmount { get; init; }
    public int DailyCount { get; init; }
    public decimal MonthlyAmount { get; init; }
    public int MonthlyCount { get; init; }
}

/// <summary>
/// Resposta de revalidação sob demanda.
/// </summary>
public record RevalidateResponse
{
    public string Message { get; init; } = string.Empty;
    public DateTime EstimatedCompletionAt { get; init; }
    public string TrackingId { get; init; } = string.Empty;
}

/// <summary>
/// Item do histórico de mudanças (para o membro).
/// </summary>
public record MembershipHistoryItem
{
    public DateTime ChangedAt { get; init; }
    public string? FromTier { get; init; }
    public string ToTier { get; init; } = string.Empty;
    public string Reason { get; init; } = string.Empty;
    public string Source { get; init; } = string.Empty;
}

/// <summary>
/// Resposta paginada de histórico.
/// </summary>
public record MembershipHistoryResponse
{
    public List<MembershipHistoryItem> Items { get; init; } = new();
    public int Page { get; init; }
    public int PageSize { get; init; }
    public int TotalItems { get; init; }
}

/// <summary>
/// Resposta administrativa com detalhes completos (incluindo score).
/// </summary>
public record MembershipAdminResponse
{
    public Guid MemberId { get; init; }
    public string Plan { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public string CurrentTier { get; init; } = string.Empty;
    public ScoreDetails? ScoreDetails { get; init; }
    public PaymentState PaymentState { get; init; } = new();
    public BehaviorSignals BehaviorSignals { get; init; } = new();
    public LastPolicyDecisionInfo? LastPolicyDecision { get; init; }
    public ActiveOverrideInfo? ActiveOverride { get; init; }
}

/// <summary>
/// Detalhes do score (APENAS para admin, NUNCA expor ao usuário).
/// </summary>
public record ScoreDetails
{
    public decimal ContextualScore { get; init; }
    public decimal Confidence { get; init; }
    public DateTime CalculatedAt { get; init; }
    public DateTime ExpiresAt { get; init; }
    public string Source { get; init; } = string.Empty;
}

/// <summary>
/// Estado de pagamento.
/// </summary>
public record PaymentState
{
    public DateTime? LastPaidAt { get; init; }
    public int OverdueCount { get; init; }
    public int ConsecutivePayments { get; init; }
}

/// <summary>
/// Sinais de comportamento.
/// </summary>
public record BehaviorSignals
{
    public int SuspiciousActivityCount { get; init; }
    public int RateLimitViolations { get; init; }
    public int FailedAuthCount { get; init; }
    public int ChargebackCount { get; init; }
}

/// <summary>
/// Informações da última decisão do Policy Engine.
/// </summary>
public record LastPolicyDecisionInfo
{
    public DateTime DecidedAt { get; init; }
    public string PolicyVersion { get; init; } = string.Empty;
    public string Reason { get; init; } = string.Empty;
}

/// <summary>
/// Informações sobre override ativo.
/// </summary>
public record ActiveOverrideInfo
{
    public Guid OverrideId { get; init; }
    public string OverrideTier { get; init; } = string.Empty;
    public DateTime AppliedAt { get; init; }
    public DateTime ExpiresAt { get; init; }
    public string Reason { get; init; } = string.Empty;
    public string AdminId { get; init; } = string.Empty;
}

/// <summary>
/// Request para override manual.
/// </summary>
public record MembershipOverrideRequest
{
    public string Tier { get; init; } = string.Empty;
    public string Reason { get; init; } = string.Empty;
    public int DurationDays { get; init; } = 30;
}

/// <summary>
/// Resposta de override manual.
/// </summary>
public record MembershipOverrideResponse
{
    public Guid OverrideId { get; init; }
    public DateTime AppliedAt { get; init; }
    public DateTime ExpiresAt { get; init; }
    public string PreviousTier { get; init; } = string.Empty;
    public string NewTier { get; init; } = string.Empty;
}
