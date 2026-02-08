using FastPixBff.Entities;
using FastPixBff.Models;

namespace FastPixBff.Services;

/// <summary>
/// Input para decisão do Policy Engine.
/// </summary>
public record PolicyEngineInput
{
    public Guid MemberId { get; init; }
    public MembershipTier? CurrentTier { get; init; }
    public ScoreContextual? ScoreContextual { get; init; }
    public PaymentStateInput PaymentState { get; init; } = new();
    public BehaviorSignalsInput BehaviorSignals { get; init; } = new();
    public int MembershipAgeInDays { get; init; }
    public DateTime? LastTierChangeAt { get; init; }
}

/// <summary>
/// Score contextual privado.
/// </summary>
public record ScoreContextual
{
    public decimal Value { get; init; }
    public decimal Confidence { get; init; }
    public DateTime CalculatedAt { get; init; }
    public DateTime ExpiresAt { get; init; }
    public string Source { get; init; } = "unknown";
}

/// <summary>
/// Estado de pagamento para Policy Engine.
/// </summary>
public record PaymentStateInput
{
    public string Status { get; init; } = "current";
    public DateTime? LastPaidAt { get; init; }
    public int OverdueCount { get; init; }
    public int ConsecutivePayments { get; init; }
}

/// <summary>
/// Sinais de comportamento para Policy Engine.
/// </summary>
public record BehaviorSignalsInput
{
    public int SuspiciousActivityCount { get; init; }
    public int FailedAuthCount { get; init; }
    public int RateLimitViolations { get; init; }
    public int ChargebackCount { get; init; }
}

/// <summary>
/// Output da decisão do Policy Engine.
/// </summary>
public record PolicyEngineOutput
{
    public Guid MemberId { get; init; }
    public DateTime DecidedAt { get; init; }
    public MembershipTier Tier { get; init; }
    public Entitlements Entitlements { get; init; } = new();
    public DateTime ValidUntil { get; init; }
    public DateTime NextReviewAt { get; init; }
    public string Reason { get; init; } = string.Empty;
    public List<PolicyAction> Actions { get; init; } = new();
    public string PolicyVersion { get; init; } = "1.0.0";
}

/// <summary>
/// Ação recomendada pelo Policy Engine.
/// </summary>
public record PolicyAction
{
    public string Type { get; init; } = string.Empty;
    public string Target { get; init; } = string.Empty;
    public Dictionary<string, object> Params { get; init; } = new();
}

/// <summary>
/// Interface do Policy Engine.
/// </summary>
public interface IPolicyEngineService
{
    /// <summary>
    /// Decide o Tier apropriado baseado nos inputs.
    /// </summary>
    PolicyEngineOutput DecideTier(PolicyEngineInput input);
    
    /// <summary>
    /// Obtém entitlements para um Tier específico.
    /// </summary>
    Entitlements GetEntitlements(MembershipTier tier);
}

/// <summary>
/// Serviço de Policy Engine para decisão de Tier dinâmico.
/// Implementa regras de histerese, cooldown e transição.
/// </summary>
public class PolicyEngineService : IPolicyEngineService
{
    private const string PolicyVersion = "1.0.0";
    
    // Limiares de score para transições
    private const decimal ScoreTierA = 75m;
    private const decimal ScoreTierB = 50m;
    
    // Histerese (margem para evitar flapping)
    private const decimal HysteresisMargin = 3m;
    
    // Confidence mínima por Tier
    private const decimal MinConfidenceA = 0.8m;
    private const decimal MinConfidenceB = 0.7m;
    private const decimal MinConfidenceC = 0.6m;
    
    public PolicyEngineOutput DecideTier(PolicyEngineInput input)
    {
        var now = DateTime.UtcNow;
        
        // 1. Prioridade: Inadimplência prolongada
        if (input.PaymentState.Status == "suspended")
        {
            return CreateDecision(
                input.MemberId,
                MembershipTier.C,
                "Inadimplência prolongada",
                now.AddDays(1),
                now.AddDays(1),
                new List<PolicyAction>
                {
                    new() { Type = "restrict", Target = "payment_required" }
                }
            );
        }
        
        // 2. Avaliação de score contextual
        var score = input.ScoreContextual;
        if (!IsScoreValid(score))
        {
            return CreateDecision(
                input.MemberId,
                MembershipTier.Pending,
                "Score não disponível ou expirado",
                now.AddDays(7),
                now.AddDays(3),
                new List<PolicyAction>
                {
                    new() { Type = "revalidate_score", Target = "open_finance" }
                }
            );
        }
        
        // 3. Sinais de abuso
        if (input.BehaviorSignals.SuspiciousActivityCount > 5)
        {
            return CreateDecision(
                input.MemberId,
                MembershipTier.C,
                "Atividade suspeita detectada",
                now.AddDays(7),
                now.AddDays(7),
                new List<PolicyAction>
                {
                    new() { Type = "review", Target = "fraud_team" }
                }
            );
        }
        
        // 4. Decisão baseada em score com histerese
        var newTier = CalculateTierWithHysteresis(
            score!.Value,
            score.Confidence,
            input.CurrentTier
        );
        
        var reason = $"Score {GetSemanticScore(score.Value)}, " +
                     $"confiança {(score.Confidence * 100):F0}%";
        
        var actions = GenerateActions(newTier, input.CurrentTier);
        
        var validUntil = score.ExpiresAt;
        var nextReview = CalculateNextReview(validUntil, newTier, input.MembershipAgeInDays);
        
        return CreateDecision(
            input.MemberId,
            newTier,
            reason,
            validUntil,
            nextReview,
            actions
        );
    }
    
    public Entitlements GetEntitlements(MembershipTier tier)
    {
        return tier switch
        {
            MembershipTier.A => new Entitlements
            {
                TransactionLimits = new TransactionLimits
                {
                    DailyMaxAmount = 50000.00m,
                    MonthlyMaxAmount = 500000.00m,
                    DailyMaxCount = 100,
                    MaxSingleTransaction = 10000.00m
                },
                Features = new Features
                {
                    InstantPix = true,
                    ScheduledPix = true,
                    RecurringPix = true,
                    QrCodeBatch = true,
                    WebhookPriority = "high",
                    ApiRateLimit = 1000,
                    OpenFinanceAutoRefresh = true
                },
                Support = new Support
                {
                    Priority = "high",
                    Sla = "2h"
                }
            },
            MembershipTier.B => new Entitlements
            {
                TransactionLimits = new TransactionLimits
                {
                    DailyMaxAmount = 20000.00m,
                    MonthlyMaxAmount = 200000.00m,
                    DailyMaxCount = 50,
                    MaxSingleTransaction = 5000.00m
                },
                Features = new Features
                {
                    InstantPix = true,
                    ScheduledPix = true,
                    RecurringPix = false,
                    QrCodeBatch = false,
                    WebhookPriority = "normal",
                    ApiRateLimit = 500,
                    OpenFinanceAutoRefresh = false
                },
                Support = new Support
                {
                    Priority = "normal",
                    Sla = "24h"
                }
            },
            MembershipTier.C => new Entitlements
            {
                TransactionLimits = new TransactionLimits
                {
                    DailyMaxAmount = 5000.00m,
                    MonthlyMaxAmount = 50000.00m,
                    DailyMaxCount = 20,
                    MaxSingleTransaction = 1000.00m
                },
                Features = new Features
                {
                    InstantPix = true,
                    ScheduledPix = false,
                    RecurringPix = false,
                    QrCodeBatch = false,
                    WebhookPriority = "low",
                    ApiRateLimit = 100,
                    OpenFinanceAutoRefresh = false
                },
                Support = new Support
                {
                    Priority = "low",
                    Sla = "48h"
                }
            },
            MembershipTier.Pending => new Entitlements
            {
                TransactionLimits = new TransactionLimits
                {
                    DailyMaxAmount = 1000.00m,
                    MonthlyMaxAmount = 10000.00m,
                    DailyMaxCount = 5,
                    MaxSingleTransaction = 500.00m
                },
                Features = new Features
                {
                    InstantPix = true,
                    ScheduledPix = false,
                    RecurringPix = false,
                    QrCodeBatch = false,
                    WebhookPriority = "low",
                    ApiRateLimit = 50,
                    OpenFinanceAutoRefresh = false
                },
                Support = new Support
                {
                    Priority = "low",
                    Sla = "72h"
                }
            },
            _ => throw new ArgumentException($"Tier desconhecido: {tier}")
        };
    }
    
    private static bool IsScoreValid(ScoreContextual? score)
    {
        if (score == null) return false;
        if (score.Confidence < MinConfidenceC) return false;
        if (score.ExpiresAt < DateTime.UtcNow) return false;
        if (score.Source == "unknown") return false;
        return true;
    }
    
    private static MembershipTier CalculateTierWithHysteresis(
        decimal scoreValue,
        decimal confidence,
        MembershipTier? currentTier)
    {
        // Ajusta tier baseado em confidence
        if (confidence < MinConfidenceB)
        {
            return MembershipTier.C;
        }
        
        // Sem tier atual, usa lógica simples
        if (currentTier == null)
        {
            if (scoreValue >= ScoreTierA && confidence >= MinConfidenceA)
                return MembershipTier.A;
            if (scoreValue >= ScoreTierB && confidence >= MinConfidenceB)
                return MembershipTier.B;
            return MembershipTier.C;
        }
        
        // Aplica histerese para evitar flapping
        return currentTier switch
        {
            MembershipTier.A => scoreValue < ScoreTierA - HysteresisMargin || confidence < MinConfidenceA
                ? (scoreValue >= ScoreTierB ? MembershipTier.B : MembershipTier.C)
                : MembershipTier.A,
            
            MembershipTier.B => scoreValue >= ScoreTierA + HysteresisMargin && confidence >= MinConfidenceA
                ? MembershipTier.A
                : scoreValue < ScoreTierB - HysteresisMargin
                    ? MembershipTier.C
                    : MembershipTier.B,
            
            MembershipTier.C => scoreValue >= ScoreTierB + HysteresisMargin && confidence >= MinConfidenceB
                ? (scoreValue >= ScoreTierA ? MembershipTier.A : MembershipTier.B)
                : MembershipTier.C,
            
            MembershipTier.Pending => scoreValue >= ScoreTierA && confidence >= MinConfidenceA
                ? MembershipTier.A
                : scoreValue >= ScoreTierB && confidence >= MinConfidenceB
                    ? MembershipTier.B
                    : MembershipTier.C,
            
            _ => MembershipTier.Pending
        };
    }
    
    private static string GetSemanticScore(decimal score)
    {
        return score switch
        {
            >= 75 => "elevado",
            >= 50 => "médio",
            _ => "baixo"
        };
    }
    
    private static List<PolicyAction> GenerateActions(
        MembershipTier newTier,
        MembershipTier? currentTier)
    {
        var actions = new List<PolicyAction>();
        
        if (currentTier == null || newTier == currentTier)
        {
            return actions;
        }
        
        // Upgrade
        if (newTier < currentTier)
        {
            actions.Add(new PolicyAction
            {
                Type = "notify",
                Target = "member",
                Params = new Dictionary<string, object>
                {
                    { "message", "Seu nível de acesso foi atualizado" }
                }
            });
        }
        // Downgrade
        else
        {
            actions.Add(new PolicyAction
            {
                Type = "notify",
                Target = "member",
                Params = new Dictionary<string, object>
                {
                    { "message", "Seus limites foram ajustados" }
                }
            });
        }
        
        return actions;
    }
    
    private static DateTime CalculateNextReview(
        DateTime validUntil,
        MembershipTier tier,
        int membershipAgeInDays)
    {
        // Membros novos (< 30 dias) são revisados com mais frequência
        if (membershipAgeInDays < 30)
        {
            return DateTime.UtcNow.AddDays(7);
        }
        
        // Frequência por Tier
        var reviewDays = tier switch
        {
            MembershipTier.A => 30,
            MembershipTier.B => 14,
            MembershipTier.C => 7,
            MembershipTier.Pending => 3,
            _ => 7
        };
        
        var nextReview = DateTime.UtcNow.AddDays(reviewDays);
        
        // Não pode ultrapassar a validade do score
        return nextReview > validUntil ? validUntil : nextReview;
    }
    
    private PolicyEngineOutput CreateDecision(
        Guid memberId,
        MembershipTier tier,
        string reason,
        DateTime validUntil,
        DateTime nextReviewAt,
        List<PolicyAction> actions)
    {
        return new PolicyEngineOutput
        {
            MemberId = memberId,
            DecidedAt = DateTime.UtcNow,
            Tier = tier,
            Entitlements = GetEntitlements(tier),
            ValidUntil = validUntil,
            NextReviewAt = nextReviewAt,
            Reason = reason,
            Actions = actions,
            PolicyVersion = PolicyVersion
        };
    }
}
