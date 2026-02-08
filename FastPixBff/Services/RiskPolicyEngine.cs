using System.Diagnostics;
using System.Text.Json;
using FastPixBff.Data;
using FastPixBff.Entities;
using FastPixBff.Models;
using Microsoft.EntityFrameworkCore;

namespace FastPixBff.Services;

/// <summary>
/// Motor de políticas de risco. Avalia claims e signals para gerar risk profile.
/// Implementa lógica determinística e versionada.
/// </summary>
public sealed class RiskPolicyEngine
{
    private readonly FastPixDbContext _context;
    private readonly ILogger<RiskPolicyEngine> _logger;
    private readonly ActivitySource _activitySource;
    private readonly PolicyConfiguration _config;

    public RiskPolicyEngine(
        FastPixDbContext context,
        ILogger<RiskPolicyEngine> logger)
    {
        _context = context;
        _logger = logger;
        _activitySource = new ActivitySource("FastPix.AntiFraud.PolicyEngine");
        _config = GetDefaultConfiguration();
    }

    /// <summary>
    /// Avalia risco de um assinante com base em claims e signals.
    /// </summary>
    public async Task<RiskEvaluationOutput> EvaluateAsync(
        RiskEvaluationInput input,
        CancellationToken ct = default)
    {
        using var activity = _activitySource.StartActivity("EvaluateRisk");
        activity?.SetTag("subscriber_id", input.SubscriberId);
        activity?.SetTag("trigger_event", input.TriggerEvent);

        var sw = Stopwatch.StartNew();

        try
        {
            // Step 1: Avaliar reason codes
            var reasonCodes = await EvaluateReasonCodesAsync(input, ct);
            activity?.SetTag("codes_triggered", reasonCodes.Count);

            // Step 2: Calcular nível de risco
            var riskLevel = CalculateRiskLevel(reasonCodes);
            activity?.SetTag("risk_level", riskLevel.ToString());

            // Step 3: Aplicar histerese
            if (input.CurrentRiskProfile != null)
            {
                var confidence = CalculateConfidence(reasonCodes);
                riskLevel = ApplyHysteresis(
                    input.CurrentRiskProfile.Level,
                    riskLevel,
                    confidence,
                    input.CurrentRiskProfile.EvaluatedAt);
            }

            // Step 4: Determinar controles progressivos
            var controls = DetermineControls(riskLevel);

            // Step 5: Criar risk profile
            var riskProfile = new RiskProfile
            {
                Id = Guid.NewGuid(),
                SubscriberId = input.SubscriberId,
                Level = riskLevel,
                Description = RiskMessages.GetUserMessage(riskLevel),
                PolicyVersion = _config.Version,
                EvaluatedAt = DateTime.UtcNow,
                ExpiresAt = CalculateExpirationDate(riskLevel),
                ActiveControlsJson = JsonSerializer.Serialize(controls),
                RecommendedActionsJson = JsonSerializer.Serialize(RiskMessages.GetRecommendedActions(riskLevel)),
                ReasonCodesInternal = string.Join(",", reasonCodes),
                ConfidenceScore = CalculateConfidence(reasonCodes),
                EvaluationTraceJson = JsonSerializer.Serialize(new
                {
                    claimsEvaluated = input.Claims.Count,
                    signalsEvaluated = input.Signals.Count,
                    triggeredRules = reasonCodes.Select(c => $"{c}: {ReasonCodeCatalog.GetDescription(c)}")
                }),
                IsExpired = false,
                IsAnonymized = false
            };

            var output = new RiskEvaluationOutput(
                riskProfile,
                reasonCodes,
                controls,
                riskProfile.ExpiresAt);

            sw.Stop();
            _logger.LogInformation(
                "Risk evaluation completed for {SubscriberId}: Level={Level}, Codes={Codes}, Duration={Duration}ms",
                input.SubscriberId, riskLevel, string.Join(",", reasonCodes), sw.ElapsedMilliseconds);

            return output;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error evaluating risk for subscriber {SubscriberId}", input.SubscriberId);
            throw;
        }
    }

    /// <summary>
    /// Avalia reason codes baseado em claims e signals.
    /// </summary>
    private async Task<List<string>> EvaluateReasonCodesAsync(
        RiskEvaluationInput input,
        CancellationToken ct)
    {
        var codes = new List<string>();

        // Avaliar inconsistências econômicas
        codes.AddRange(await EvaluateEconomicInconsistencies(input, ct));

        // Avaliar abuso de produto
        codes.AddRange(await EvaluateProductAbuse(input, ct));

        // Avaliar colisões de perfil
        codes.AddRange(await EvaluateProfileCollisions(input, ct));

        return codes.Distinct().ToList();
    }

    private async Task<List<string>> EvaluateEconomicInconsistencies(
        RiskEvaluationInput input,
        CancellationToken ct)
    {
        var codes = new List<string>();

        // ECO_001: Renda declarada inconsistente com saldo médio
        var incomeClaim = input.Claims.FirstOrDefault(c => c.Type == ClaimType.EstimatedMonthlyIncome);
        var balanceSignal = input.Signals.FirstOrDefault(s => s.Type == SignalType.BalanceStability);
        
        if (incomeClaim != null && balanceSignal != null)
        {
            // Lógica simplificada: verificar se há inconsistência
            if (IsInconsistent(incomeClaim, balanceSignal))
            {
                codes.Add(ReasonCodeCatalog.ECO_001);
            }
        }

        // ECO_002: Valor de cobrança desproporcional à capacidade
        var recentCharge = await _context.Charges
            .Where(c => c.SubscriberId == input.SubscriberId)
            .OrderByDescending(c => c.CreatedAt)
            .FirstOrDefaultAsync(ct);

        if (recentCharge != null)
        {
            var proofOfReserve = await _context.ProofOfReserves
                .Where(p => p.SubscriberId == input.SubscriberId && p.IsValid)
                .OrderByDescending(p => p.VerifiedAt)
                .FirstOrDefaultAsync(ct);

            if (proofOfReserve != null && IsAmountDisproportion(recentCharge.Amount, proofOfReserve.VerifiedCapacity))
            {
                codes.Add(ReasonCodeCatalog.ECO_002);
            }
        }

        // ECO_004: Conta bancária muito recente
        var accountAgeSignal = input.Signals.FirstOrDefault(s => s.Type == SignalType.AccountAgeRange);
        if (accountAgeSignal != null && accountAgeSignal.AbstractValue == "VERY_RECENT")
        {
            if (incomeClaim != null)
            {
                codes.Add(ReasonCodeCatalog.ECO_004);
            }
        }

        return codes;
    }

    private async Task<List<string>> EvaluateProductAbuse(
        RiskEvaluationInput input,
        CancellationToken ct)
    {
        var codes = new List<string>();

        // ABU_001: Velocidade de criação de cobranças suspeita
        var recentChargesCount = await _context.Charges
            .Where(c => c.SubscriberId == input.SubscriberId &&
                        c.CreatedAt >= DateTime.UtcNow.AddHours(-1))
            .CountAsync(ct);

        if (recentChargesCount > 10)
        {
            codes.Add(ReasonCodeCatalog.ABU_001);
        }

        // ABU_004: Padrão de teste de limites
        var last5Charges = await _context.Charges
            .Where(c => c.SubscriberId == input.SubscriberId)
            .OrderByDescending(c => c.CreatedAt)
            .Take(5)
            .Select(c => c.Amount)
            .ToListAsync(ct);

        if (last5Charges.Count >= 5 && IsIncrementalPattern(last5Charges))
        {
            codes.Add(ReasonCodeCatalog.ABU_004);
        }

        return codes;
    }

    private async Task<List<string>> EvaluateProfileCollisions(
        RiskEvaluationInput input,
        CancellationToken ct)
    {
        var codes = new List<string>();

        // COL_001: Múltiplas identidades no mesmo dispositivo
        var deviceSignal = input.Signals.FirstOrDefault(s => s.Type == SignalType.DeviceFingerprint);
        if (deviceSignal != null)
        {
            var accountsOnDevice = await _context.Signals
                .Where(s => s.Type == SignalType.DeviceFingerprint &&
                            s.AbstractValue == deviceSignal.AbstractValue &&
                            s.SubscriberId != input.SubscriberId)
                .Select(s => s.SubscriberId)
                .Distinct()
                .CountAsync(ct);

            if (accountsOnDevice > 3)
            {
                codes.Add(ReasonCodeCatalog.COL_001);
            }
        }

        // COL_002: IP compartilhado com perfis de risco elevado
        var ipSignal = input.Signals.FirstOrDefault(s => s.Type == SignalType.IpReputation);
        if (ipSignal != null && ipSignal.AbstractValue == "LOW")
        {
            codes.Add(ReasonCodeCatalog.COL_002);
        }

        return codes;
    }

    /// <summary>
    /// Calcula nível de risco baseado em reason codes.
    /// </summary>
    private RiskLevel CalculateRiskLevel(List<string> reasonCodes)
    {
        if (reasonCodes.Count == 0)
            return RiskLevel.BAIXO;

        int criticalCount = reasonCodes.Count(ReasonCodeCatalog.IsCritical);
        int highCount = reasonCodes.Count(ReasonCodeCatalog.IsHigh);
        int mediumCount = reasonCodes.Count(ReasonCodeCatalog.IsMedium);

        if (criticalCount >= 1)
            return RiskLevel.CRÍTICO;

        if (highCount >= 2 || (highCount >= 1 && mediumCount >= 2))
            return RiskLevel.ALTO;

        if (mediumCount >= 3 || highCount >= 1)
            return RiskLevel.MÉDIO;

        return RiskLevel.BAIXO;
    }

    /// <summary>
    /// Aplica histerese para evitar oscilações rápidas de nível.
    /// </summary>
    private RiskLevel ApplyHysteresis(
        RiskLevel currentLevel,
        RiskLevel calculatedLevel,
        decimal confidence,
        DateTime lastChangeAt)
    {
        var daysSinceChange = (DateTime.UtcNow - lastChangeAt).Days;

        // Se mudou recentemente, mantém nível atual
        if (daysSinceChange < _config.Hysteresis.MinDaysBetweenLevelChange)
            return currentLevel;

        // Se nível subiu, exige alta confiança
        if (calculatedLevel > currentLevel && confidence < _config.Hysteresis.UpliftThreshold)
            return currentLevel;

        // Se nível desceu, permite com menor confiança
        if (calculatedLevel < currentLevel && confidence < _config.Hysteresis.DowngradeThreshold)
            return currentLevel;

        return calculatedLevel;
    }

    /// <summary>
    /// Calcula score de confiança da avaliação.
    /// </summary>
    private decimal CalculateConfidence(List<string> reasonCodes)
    {
        if (reasonCodes.Count == 0)
            return 1.0m;

        // Quanto mais códigos, menor a confiança (mais complexo o caso)
        return Math.Max(0.3m, 1.0m - (reasonCodes.Count * 0.1m));
    }

    /// <summary>
    /// Determina controles progressivos com base no nível de risco.
    /// </summary>
    private List<ProgressiveControlDto> DetermineControls(RiskLevel level)
    {
        return level switch
        {
            RiskLevel.BAIXO => new List<ProgressiveControlDto>(),

            RiskLevel.MÉDIO => new List<ProgressiveControlDto>
            {
                new("email_verify", "RequireEmailVerification",
                    RiskMessages.GetControlDescription(ControlType.RequireEmailVerification),
                    new Dictionary<string, object>()),
                new("enhanced_log", "LimitChargeFrequency",
                    RiskMessages.GetControlDescription(ControlType.LimitChargeFrequency),
                    new Dictionary<string, object> { { "max_per_day", 10 } })
            },

            RiskLevel.ALTO => new List<ProgressiveControlDto>
            {
                new("require_2fa", "Require2FA",
                    RiskMessages.GetControlDescription(ControlType.Require2FA),
                    new Dictionary<string, object>()),
                new("limit_amount", "LimitChargeAmount",
                    RiskMessages.GetControlDescription(ControlType.LimitChargeAmount),
                    new Dictionary<string, object> { { "max_amount", 500 } }),
                new("limit_freq", "LimitChargeFrequency",
                    RiskMessages.GetControlDescription(ControlType.LimitChargeFrequency),
                    new Dictionary<string, object> { { "max_per_day", 5 } })
            },

            RiskLevel.CRÍTICO => new List<ProgressiveControlDto>
            {
                new("manual_review", "RequireManualReview",
                    RiskMessages.GetControlDescription(ControlType.RequireManualReview),
                    new Dictionary<string, object>()),
                new("severe_limit", "LimitChargeAmount",
                    RiskMessages.GetControlDescription(ControlType.LimitChargeAmount),
                    new Dictionary<string, object> { { "max_amount", 100 } }),
                new("cooldown", "LimitChargeFrequency",
                    RiskMessages.GetControlDescription(ControlType.LimitChargeFrequency),
                    new Dictionary<string, object> { { "max_per_day", 1 }, { "cooldown_hours", 24 } }),
                new("proof_reserve", "RequireProofOfReserve",
                    RiskMessages.GetControlDescription(ControlType.RequireProofOfReserve),
                    new Dictionary<string, object>())
            },

            _ => new List<ProgressiveControlDto>()
        };
    }

    /// <summary>
    /// Calcula data de expiração baseado no nível de risco.
    /// </summary>
    private DateTime CalculateExpirationDate(RiskLevel level)
    {
        var days = _config.ExpirationDays.TryGetValue(level.ToString(), out var d) ? d : 30;
        return DateTime.UtcNow.AddDays(days);
    }

    /// <summary>
    /// Configuração padrão de política (versão 1).
    /// </summary>
    private static PolicyConfiguration GetDefaultConfiguration()
    {
        return new PolicyConfiguration(
            Version: 1,
            ReasonCodeWeights: new Dictionary<string, decimal>
            {
                { ReasonCodeCatalog.ECO_001, 0.3m },
                { ReasonCodeCatalog.ECO_002, 0.7m },
                { ReasonCodeCatalog.ABU_003, 1.0m }
            },
            ExpirationDays: new Dictionary<string, int>
            {
                { "BAIXO", 90 },
                { "MÉDIO", 30 },
                { "ALTO", 15 },
                { "CRÍTICO", 7 }
            },
            ConfidenceThreshold: 0.6m,
            Hysteresis: new HysteresisConfiguration(
                MinDaysBetweenLevelChange: 7,
                UpliftThreshold: 0.8m,
                DowngradeThreshold: 0.4m
            )
        );
    }

    // Helper methods
    
    /// <summary>
    /// Verifica inconsistência entre claim e signal.
    /// TODO: Implement actual inconsistency detection logic based on business rules.
    /// </summary>
    private static bool IsInconsistent(Claim claim, Signal signal)
    {
        // Placeholder: sempre retorna true para desenvolvimento
        // Em produção, implementar lógica real de correlação
        return true;
    }
    
    /// <summary>
    /// Verifica se valor da cobrança é desproporcional à capacidade financeira.
    /// </summary>
    private static bool IsAmountDisproportion(decimal amount, CapacityLevel capacity)
    {
        return capacity switch
        {
            CapacityLevel.VeryLow => amount > 1000,
            CapacityLevel.Low => amount > 5000,
            CapacityLevel.Medium => amount > 20000,
            CapacityLevel.High => amount > 100000,
            CapacityLevel.VeryHigh => false, // No limit for very high capacity
            _ => amount > 1000
        };
    }
    private static bool IsIncrementalPattern(List<decimal> amounts)
    {
        for (int i = 1; i < amounts.Count; i++)
        {
            if (amounts[i] <= amounts[i - 1])
                return false;
        }
        return true;
    }
}
