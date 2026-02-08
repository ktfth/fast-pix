using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using FastPixBff.Data;
using FastPixBff.Entities;
using FastPixBff.Models;
using Microsoft.EntityFrameworkCore;

namespace FastPixBff.Services;

/// <summary>
/// Serviço de orquestração para avaliação e gerenciamento de risco.
/// Implementa ciclo de vida completo: avaliação, reavaliação, expiração.
/// </summary>
public sealed class RiskService
{
    private readonly FastPixDbContext _context;
    private readonly RiskPolicyEngine _policyEngine;
    private readonly ILogger<RiskService> _logger;

    public RiskService(
        FastPixDbContext context,
        RiskPolicyEngine policyEngine,
        ILogger<RiskService> logger)
    {
        _context = context;
        _policyEngine = policyEngine;
        _logger = logger;
    }

    /// <summary>
    /// Obtém perfil de risco atual de um assinante (user-facing).
    /// </summary>
    public async Task<RiskProfileResponse?> GetCurrentProfileAsync(
        Guid subscriberId,
        CancellationToken ct = default)
    {
        var profile = await _context.RiskProfiles
            .Where(r => r.SubscriberId == subscriberId && !r.IsExpired)
            .OrderByDescending(r => r.EvaluatedAt)
            .FirstOrDefaultAsync(ct);

        if (profile == null)
            return null;

        // Verifica se expirou
        if (DateTime.UtcNow >= profile.ExpiresAt)
        {
            profile.IsExpired = true;
            await _context.SaveChangesAsync(ct);
            
            // Dispara reavaliação automática em background
            try
            {
                _ = Task.Run(async () => 
                {
                    try
                    {
                        await TriggerReevaluationAsync(subscriberId, "automatic_expiration", ct);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error during automatic re-evaluation for {SubscriberId}", subscriberId);
                    }
                }, ct);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to start automatic re-evaluation task for {SubscriberId}", subscriberId);
            }
            
            return null;
        }

        var controls = JsonSerializer.Deserialize<List<ProgressiveControlDto>>(profile.ActiveControlsJson) ?? new();
        var actions = JsonSerializer.Deserialize<List<string>>(profile.RecommendedActionsJson) ?? new();

        return new RiskProfileResponse(
            RiskLevel: profile.Level.ToString(),
            Description: profile.Description,
            EvaluatedAt: profile.EvaluatedAt,
            NextReviewAt: profile.ExpiresAt,
            ActiveControls: controls.Select(c => new ActiveControlInfo(c.Type, c.Description)).ToList(),
            RecommendedActions: actions
        );
    }

    /// <summary>
    /// Dispara avaliação de risco para um assinante.
    /// </summary>
    public async Task<RiskProfile> TriggerReevaluationAsync(
        Guid subscriberId,
        string triggerReason,
        CancellationToken ct = default)
    {
        _logger.LogInformation("Starting risk evaluation for {SubscriberId}, trigger: {Trigger}",
            subscriberId, triggerReason);

        // Prepara input
        var input = await PrepareEvaluationInputAsync(subscriberId, triggerReason, ct);

        // Executa avaliação
        var output = await _policyEngine.EvaluateAsync(input, ct);

        // Marca perfil anterior como expirado
        if (input.CurrentRiskProfile != null)
        {
            input.CurrentRiskProfile.IsExpired = true;
        }

        // Salva novo perfil
        await _context.RiskProfiles.AddAsync(output.RiskProfile, ct);

        // Registra avaliação para auditoria
        var evaluation = new RiskEvaluation
        {
            Id = Guid.NewGuid(),
            SubscriberId = subscriberId,
            EvaluatedAt = DateTime.UtcNow,
            ResultLevel = output.RiskProfile.Level,
            TriggerReason = triggerReason,
            InputSnapshotJson = JsonSerializer.Serialize(new
            {
                claims = input.Claims.Select(c => new { c.Id, c.Type, c.Status }),
                signals = input.Signals.Select(s => new { s.Id, s.Type, s.Source, s.AbstractValue })
            }),
            OutputSnapshotJson = JsonSerializer.Serialize(new
            {
                riskLevel = output.RiskProfile.Level,
                reasonCodes = output.TriggeredReasonCodes,
                controls = output.AppliedControls
            }),
            PolicyVersion = output.RiskProfile.PolicyVersion,
            ReasonCodes = string.Join(",", output.TriggeredReasonCodes),
            ConfidenceScore = output.RiskProfile.ConfidenceScore
        };

        // Calcula hash para auditoria imutável
        var previousEval = await _context.RiskEvaluations
            .OrderByDescending(e => e.EvaluatedAt)
            .FirstOrDefaultAsync(ct);

        if (previousEval != null)
        {
            evaluation.PreviousHash = previousEval.AuditHash;
        }

        evaluation.AuditHash = ComputeAuditHash(evaluation);

        await _context.RiskEvaluations.AddAsync(evaluation, ct);

        // Aplica controles ativos
        await ApplyControlsAsync(subscriberId, output.AppliedControls, ct);

        await _context.SaveChangesAsync(ct);

        _logger.LogInformation("Risk evaluation completed for {SubscriberId}: {Level}",
            subscriberId, output.RiskProfile.Level);

        return output.RiskProfile;
    }

    /// <summary>
    /// Verifica capacidade financeira via Belvo e atualiza perfil.
    /// </summary>
    public async Task<VerifyCapacityResponse> VerifyCapacityAsync(
        Guid subscriberId,
        string belvoLinkId,
        CancellationToken ct = default)
    {
        // Verifica cooldown
        if (!await CanConnectBelvoAsync(subscriberId, ct))
        {
            return new VerifyCapacityResponse(
                Verified: false,
                Message: "Você atingiu o limite de verificações. Tente novamente mais tarde."
            );
        }

        try
        {
            // Aqui integraria com Belvo para obter sinais abstratos
            // TODO: Replace with actual Belvo API integration
            // var belvoData = await _belvoService.GetAccountBalance(belvoLinkId);
            // var capacity = AbstractCapacity(belvoData.AverageBalance);
            
            // Por ora, simulamos a capacidade como Medium
            var capacity = CapacityLevel.Medium;

            // Cria prova de lastro
            var proof = new ProofOfReserve
            {
                Id = Guid.NewGuid(),
                SubscriberId = subscriberId,
                BelvoLinkId = belvoLinkId,
                VerifiedCapacity = capacity,
                VerifiedAt = DateTime.UtcNow,
                ValidUntil = DateTime.UtcNow.AddDays(90),
                IsValid = true
            };

            await _context.ProofOfReserves.AddAsync(proof, ct);

            // Cria signal abstrato
            var signal = new Signal
            {
                Id = Guid.NewGuid(),
                SubscriberId = subscriberId,
                Type = SignalType.BalanceStability,
                Source = SignalSource.BelvoOpenFinance,
                AbstractValue = capacity.ToString(),
                CapturedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddDays(90),
                IsExpired = false
            };

            await _context.Signals.AddAsync(signal, ct);

            // Registra cooldown
            await SetCooldownAsync(subscriberId, "belvo_connect", 24, ct);

            await _context.SaveChangesAsync(ct);

            // Dispara reavaliação
            var newProfile = await TriggerReevaluationAsync(subscriberId, "capacity_verification", ct);

            return new VerifyCapacityResponse(
                Verified: true,
                Message: "Capacidade financeira verificada com sucesso",
                NewRiskLevel: newProfile.Level.ToString(),
                ValidUntil: proof.ValidUntil
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error verifying capacity for {SubscriberId}", subscriberId);
            return new VerifyCapacityResponse(
                Verified: false,
                Message: "Erro ao verificar capacidade. Tente novamente."
            );
        }
    }

    /// <summary>
    /// Declara um claim pelo usuário.
    /// </summary>
    public async Task<DeclareClaimResponse> DeclareClaimAsync(
        Guid subscriberId,
        ClaimType type,
        Dictionary<string, object> value,
        CancellationToken ct = default)
    {
        var claim = new Claim
        {
            Id = Guid.NewGuid(),
            SubscriberId = subscriberId,
            Type = type,
            ValueJson = JsonSerializer.Serialize(value),
            DeclaredAt = DateTime.UtcNow,
            Status = ClaimStatus.Declared
        };

        await _context.Claims.AddAsync(claim, ct);
        await _context.SaveChangesAsync(ct);

        // Dispara reavaliação em background
        try
        {
            _ = Task.Run(async () =>
            {
                try
                {
                    await TriggerReevaluationAsync(subscriberId, "claim_declared", ct);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error during re-evaluation after claim for {SubscriberId}", subscriberId);
                }
            }, ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to start re-evaluation task for {SubscriberId}", subscriberId);
        }

        return new DeclareClaimResponse(
            ClaimId: claim.Id,
            Status: claim.Status.ToString(),
            Message: "Declaração registrada com sucesso"
        );
    }

    /// <summary>
    /// Obtém perfil completo para admin (com reason codes).
    /// </summary>
    public async Task<AdminRiskProfileResponse?> GetAdminProfileAsync(
        Guid subscriberId,
        CancellationToken ct = default)
    {
        var profile = await _context.RiskProfiles
            .Where(r => r.SubscriberId == subscriberId && !r.IsExpired)
            .OrderByDescending(r => r.EvaluatedAt)
            .FirstOrDefaultAsync(ct);

        if (profile == null)
            return null;

        var controls = JsonSerializer.Deserialize<List<ProgressiveControlDto>>(profile.ActiveControlsJson) ?? new();
        var trace = JsonSerializer.Deserialize<Dictionary<string, object>>(profile.EvaluationTraceJson) ?? new();

        return new AdminRiskProfileResponse(
            SubscriberId: subscriberId,
            RiskLevel: profile.Level.ToString(),
            ConfidenceScore: profile.ConfidenceScore,
            EvaluatedAt: profile.EvaluatedAt,
            ExpiresAt: profile.ExpiresAt,
            PolicyVersion: profile.PolicyVersion,
            ReasonCodes: profile.ReasonCodesInternal.Split(',', StringSplitOptions.RemoveEmptyEntries).ToList(),
            ActiveControls: controls.Select(c => new AdminControlInfo(
                ControlId: c.ControlId,
                Type: c.Type,
                Parameters: c.Parameters,
                AppliedAt: profile.EvaluatedAt
            )).ToList(),
            EvaluationTrace: new EvaluationTrace(
                ClaimsEvaluated: trace.TryGetValue("claimsEvaluated", out var ce) ? Convert.ToInt32(ce) : 0,
                SignalsEvaluated: trace.TryGetValue("signalsEvaluated", out var se) ? Convert.ToInt32(se) : 0,
                TriggeredRules: new List<string>()
            )
        );
    }

    /// <summary>
    /// Lista histórico de avaliações.
    /// </summary>
    public async Task<List<EvaluationHistoryItem>> GetEvaluationHistoryAsync(
        Guid subscriberId,
        int page = 1,
        int pageSize = 20,
        CancellationToken ct = default)
    {
        var evaluations = await _context.RiskEvaluations
            .Where(e => e.SubscriberId == subscriberId)
            .OrderByDescending(e => e.EvaluatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return evaluations.Select(e => new EvaluationHistoryItem(
            EvaluationId: e.Id,
            EvaluatedAt: e.EvaluatedAt,
            RiskLevel: e.ResultLevel.ToString(),
            TriggerReason: e.TriggerReason,
            ReasonCodes: e.ReasonCodes.Split(',', StringSplitOptions.RemoveEmptyEntries).ToList(),
            PolicyVersion: e.PolicyVersion
        )).ToList();
    }

    /// <summary>
    /// Prepara input para avaliação de risco.
    /// </summary>
    private async Task<RiskEvaluationInput> PrepareEvaluationInputAsync(
        Guid subscriberId,
        string triggerReason,
        CancellationToken ct)
    {
        // Busca claims ativos
        var claims = await _context.Claims
            .Where(c => c.SubscriberId == subscriberId &&
                        c.Status != ClaimStatus.Invalidated)
            .ToListAsync(ct);

        // Busca signals não expirados
        var signals = await _context.Signals
            .Where(s => s.SubscriberId == subscriberId &&
                        !s.IsExpired &&
                        s.ExpiresAt > DateTime.UtcNow)
            .ToListAsync(ct);

        // Busca perfil atual
        var currentProfile = await _context.RiskProfiles
            .Where(r => r.SubscriberId == subscriberId && !r.IsExpired)
            .OrderByDescending(r => r.EvaluatedAt)
            .FirstOrDefaultAsync(ct);

        return new RiskEvaluationInput(
            SubscriberId: subscriberId,
            Claims: claims,
            Signals: signals,
            CurrentRiskProfile: currentProfile,
            TriggerEvent: triggerReason
        );
    }

    /// <summary>
    /// Aplica controles progressivos ao assinante.
    /// </summary>
    private async Task ApplyControlsAsync(
        Guid subscriberId,
        List<ProgressiveControlDto> controls,
        CancellationToken ct)
    {
        // Desativa controles antigos
        var existingControls = await _context.ActiveControls
            .Where(c => c.SubscriberId == subscriberId && c.IsActive)
            .ToListAsync(ct);

        foreach (var control in existingControls)
        {
            control.IsActive = false;
            control.RemovedAt = DateTime.UtcNow;
        }

        // Adiciona novos controles
        foreach (var control in controls)
        {
            var activeControl = new ActiveControl
            {
                Id = Guid.NewGuid(),
                SubscriberId = subscriberId,
                ControlId = control.ControlId,
                Type = Enum.Parse<ControlType>(control.Type),
                ParametersJson = JsonSerializer.Serialize(control.Parameters),
                AppliedAt = DateTime.UtcNow,
                IsActive = true
            };

            await _context.ActiveControls.AddAsync(activeControl, ct);
        }
    }

    /// <summary>
    /// Verifica se pode conectar Belvo (cooldown).
    /// </summary>
    private async Task<bool> CanConnectBelvoAsync(Guid subscriberId, CancellationToken ct)
    {
        var weeklyConnections = await _context.ProofOfReserves
            .Where(p => p.SubscriberId == subscriberId &&
                        p.VerifiedAt >= DateTime.UtcNow.AddDays(-7))
            .CountAsync(ct);

        return weeklyConnections < 5;
    }

    /// <summary>
    /// Define cooldown para uma ação.
    /// </summary>
    private async Task SetCooldownAsync(
        Guid subscriberId,
        string actionType,
        int hours,
        CancellationToken ct)
    {
        var tracker = new CooldownTracker
        {
            Id = Guid.NewGuid(),
            SubscriberId = subscriberId,
            ActionType = actionType,
            LastActionAt = DateTime.UtcNow,
            CooldownUntil = DateTime.UtcNow.AddHours(hours)
        };

        await _context.CooldownTrackers.AddAsync(tracker, ct);
    }

    /// <summary>
    /// Calcula hash de auditoria para uma avaliação.
    /// </summary>
    private static string ComputeAuditHash(RiskEvaluation evaluation)
    {
        using var sha256 = SHA256.Create();
        var data = $"{evaluation.SubscriberId}|{evaluation.EvaluatedAt:O}|" +
                   $"{evaluation.ResultLevel}|{evaluation.ReasonCodes}|" +
                   $"{evaluation.PreviousHash ?? "genesis"}";
        var bytes = Encoding.UTF8.GetBytes(data);
        var hash = sha256.ComputeHash(bytes);
        return Convert.ToBase64String(hash);
    }
}
