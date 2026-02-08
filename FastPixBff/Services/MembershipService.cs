using System.Text.Json;
using FastPixBff.Data;
using FastPixBff.Entities;
using FastPixBff.Models;
using Microsoft.EntityFrameworkCore;

namespace FastPixBff.Services;

/// <summary>
/// Interface do serviço de Membership.
/// </summary>
public interface IMembershipService
{
    Task<Membership> GetOrCreateMembershipAsync(Guid subscriberId, CancellationToken ct = default);
    Task<MembershipCurrentResponse> GetCurrentStateAsync(Guid subscriberId, CancellationToken ct = default);
    Task<MembershipHistoryResponse> GetHistoryAsync(Guid subscriberId, int page, int pageSize, CancellationToken ct = default);
    Task<string> RequestRevalidationAsync(Guid subscriberId, CancellationToken ct = default);
    Task<MembershipAdminResponse> GetAdminDetailsAsync(Guid subscriberId, CancellationToken ct = default);
    Task<MembershipOverrideResponse> ApplyOverrideAsync(Guid subscriberId, MembershipOverrideRequest request, string adminId, string adminName, CancellationToken ct = default);
    Task EvaluateAndUpdateMembershipAsync(Guid subscriberId, CancellationToken ct = default);
    Task UpdatePaymentStatusAsync(Guid subscriberId, string status, CancellationToken ct = default);
    Task UpdateScoreFromOpenFinanceAsync(Guid subscriberId, string linkId, CancellationToken ct = default);
}

/// <summary>
/// Serviço de gestão de Membership dinâmico.
/// </summary>
public class MembershipService : IMembershipService
{
    private readonly FastPixDbContext _context;
    private readonly IPolicyEngineService _policyEngine;
    private readonly IOpenFinanceService _openFinanceService;
    private readonly ILogger<MembershipService> _logger;
    
    public MembershipService(
        FastPixDbContext context,
        IPolicyEngineService policyEngine,
        IOpenFinanceService openFinanceService,
        ILogger<MembershipService> logger)
    {
        _context = context;
        _policyEngine = policyEngine;
        _openFinanceService = openFinanceService;
        _logger = logger;
    }
    
    public async Task<Membership> GetOrCreateMembershipAsync(Guid subscriberId, CancellationToken ct = default)
    {
        var membership = await _context.Memberships
            .FirstOrDefaultAsync(m => m.SubscriberId == subscriberId, ct);
        
        if (membership != null)
        {
            return membership;
        }
        
        // Criar novo membership
        var now = DateTime.UtcNow;
        membership = new Membership
        {
            Id = Guid.NewGuid(),
            SubscriberId = subscriberId,
            Plan = "Free",
            Status = MembershipStatus.Active,
            CurrentTier = MembershipTier.Pending,
            TierValidUntil = now.AddDays(7),
            NextReviewAt = now.AddDays(3),
            CreatedAt = now,
            UpdatedAt = now
        };
        
        _context.Memberships.Add(membership);
        
        // Registrar histórico inicial
        var history = new MembershipHistory
        {
            Id = Guid.NewGuid(),
            MembershipId = membership.Id,
            FromTier = null,
            ToTier = MembershipTier.Pending,
            FromStatus = null,
            ToStatus = MembershipStatus.Active,
            Reason = "Membership criado",
            Source = "SYSTEM",
            ChangedAt = now
        };
        
        _context.MembershipHistories.Add(history);
        await _context.SaveChangesAsync(ct);
        
        _logger.LogInformation("Membership criado para subscriber {SubscriberId}", subscriberId);
        
        return membership;
    }
    
    public async Task<MembershipCurrentResponse> GetCurrentStateAsync(Guid subscriberId, CancellationToken ct = default)
    {
        var membership = await _context.Memberships
            .Include(m => m.Overrides)
            .FirstOrDefaultAsync(m => m.SubscriberId == subscriberId, ct);
        
        if (membership == null)
        {
            throw new InvalidOperationException("Membership não encontrado");
        }
        
        // Verifica se há override ativo
        var activeOverride = membership.Overrides
            .FirstOrDefault(o => o.IsActive);
        
        var effectiveTier = activeOverride?.OverrideTier ?? membership.CurrentTier;
        var entitlements = _policyEngine.GetEntitlements(effectiveTier);
        
        // Buscar uso atual (simplificado - em produção, consultar agregações)
        var today = DateTime.UtcNow.Date;
        var monthStart = new DateTime(today.Year, today.Month, 1);
        
        var dailyCharges = await _context.Charges
            .Where(c => c.SubscriberId == subscriberId && c.CreatedAt >= today)
            .ToListAsync(ct);
        
        var monthlyCharges = await _context.Charges
            .Where(c => c.SubscriberId == subscriberId && c.CreatedAt >= monthStart)
            .ToListAsync(ct);
        
        var currentUsage = new CurrentUsage
        {
            DailyAmount = dailyCharges.Sum(c => c.Amount),
            DailyCount = dailyCharges.Count,
            MonthlyAmount = monthlyCharges.Sum(c => c.Amount),
            MonthlyCount = monthlyCharges.Count
        };
        
        return new MembershipCurrentResponse
        {
            Plan = membership.Plan,
            Status = membership.Status.ToString().ToLowerInvariant(),
            Tier = GetTierInfo(effectiveTier),
            Entitlements = entitlements,
            CurrentUsage = currentUsage,
            ValidUntil = membership.TierValidUntil,
            NextReviewAt = membership.NextReviewAt
        };
    }
    
    public async Task<MembershipHistoryResponse> GetHistoryAsync(
        Guid subscriberId,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        var membership = await _context.Memberships
            .FirstOrDefaultAsync(m => m.SubscriberId == subscriberId, ct);
        
        if (membership == null)
        {
            throw new InvalidOperationException("Membership não encontrado");
        }
        
        var query = _context.MembershipHistories
            .Where(h => h.MembershipId == membership.Id)
            .OrderByDescending(h => h.ChangedAt);
        
        var totalItems = await query.CountAsync(ct);
        
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(h => new MembershipHistoryItem
            {
                ChangedAt = h.ChangedAt,
                FromTier = h.FromTier.HasValue ? h.FromTier.Value.ToString() : null,
                ToTier = h.ToTier.ToString(),
                Reason = GetGenericReason(h.Reason),
                Source = h.Source
            })
            .ToListAsync(ct);
        
        return new MembershipHistoryResponse
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalItems = totalItems
        };
    }
    
    public async Task<string> RequestRevalidationAsync(Guid subscriberId, CancellationToken ct = default)
    {
        var membership = await GetOrCreateMembershipAsync(subscriberId, ct);
        
        // TODO: Implementar rate limiting (1x por semana)
        // Criar tabela de tracking de revalidações por subscriber
        // Verificar última revalidação e rejeitar se < 7 dias
        
        var trackingId = $"rev_{Guid.NewGuid():N}";
        
        // Em produção, enfileirar tarefa assíncrona
        // Por ora, executa imediatamente
        await EvaluateAndUpdateMembershipAsync(subscriberId, ct);
        
        _logger.LogInformation("Revalidação solicitada para subscriber {SubscriberId}, tracking {TrackingId}",
            subscriberId, trackingId);
        
        return trackingId;
    }
    
    public async Task<MembershipAdminResponse> GetAdminDetailsAsync(Guid subscriberId, CancellationToken ct = default)
    {
        var membership = await _context.Memberships
            .Include(m => m.Decisions.OrderByDescending(d => d.DecidedAt).Take(1))
            .Include(m => m.Overrides)
            .FirstOrDefaultAsync(m => m.SubscriberId == subscriberId, ct);
        
        if (membership == null)
        {
            throw new InvalidOperationException("Membership não encontrado");
        }
        
        var activeOverride = membership.Overrides.FirstOrDefault(o => o.IsActive);
        
        var lastDecision = membership.Decisions.FirstOrDefault();
        
        return new MembershipAdminResponse
        {
            MemberId = subscriberId,
            Plan = membership.Plan,
            Status = membership.Status.ToString(),
            CurrentTier = membership.CurrentTier.ToString(),
            ScoreDetails = membership.ContextualScore.HasValue ? new ScoreDetails
            {
                ContextualScore = membership.ContextualScore.Value,
                Confidence = membership.ScoreConfidence ?? 0,
                CalculatedAt = membership.ScoreCalculatedAt ?? DateTime.MinValue,
                ExpiresAt = membership.ScoreExpiresAt ?? DateTime.MinValue,
                Source = membership.ScoreSource ?? "unknown"
            } : null,
            PaymentState = new PaymentState
            {
                LastPaidAt = membership.LastPaidAt,
                OverdueCount = membership.OverdueCount,
                ConsecutivePayments = membership.ConsecutivePayments
            },
            BehaviorSignals = new BehaviorSignals
            {
                // TODO: Buscar sinais reais do banco
                // Criar tabela de tracking para:
                // - suspiciousActivityCount (tentativas de fraude)
                // - rateLimitViolations (violações de rate limit)
                // - failedAuthCount (tentativas de auth falhadas)
                // - chargebackCount (estornos)
                SuspiciousActivityCount = 0,
                RateLimitViolations = 0,
                FailedAuthCount = 0,
                ChargebackCount = 0
            },
            LastPolicyDecision = lastDecision != null ? new LastPolicyDecisionInfo
            {
                DecidedAt = lastDecision.DecidedAt,
                PolicyVersion = lastDecision.PolicyVersion,
                Reason = lastDecision.Reason
            } : null,
            ActiveOverride = activeOverride != null ? new ActiveOverrideInfo
            {
                OverrideId = activeOverride.Id,
                OverrideTier = activeOverride.OverrideTier.ToString(),
                AppliedAt = activeOverride.AppliedAt,
                ExpiresAt = activeOverride.ExpiresAt,
                Reason = activeOverride.Reason,
                AdminId = activeOverride.AdminId
            } : null
        };
    }
    
    public async Task<MembershipOverrideResponse> ApplyOverrideAsync(
        Guid subscriberId,
        MembershipOverrideRequest request,
        string adminId,
        string adminName,
        CancellationToken ct = default)
    {
        var membership = await GetOrCreateMembershipAsync(subscriberId, ct);
        
        if (!Enum.TryParse<MembershipTier>(request.Tier, out var tierEnum))
        {
            throw new ArgumentException($"Tier inválido: {request.Tier}");
        }
        
        var now = DateTime.UtcNow;
        var expiresAt = now.AddDays(request.DurationDays);
        
        var membershipOverride = new MembershipOverride
        {
            Id = Guid.NewGuid(),
            MembershipId = membership.Id,
            OverrideTier = tierEnum,
            Reason = request.Reason,
            AdminId = adminId,
            AdminName = adminName,
            AppliedAt = now,
            ExpiresAt = expiresAt,
            IsRevoked = false
        };
        
        _context.MembershipOverrides.Add(membershipOverride);
        
        // Registrar histórico
        var history = new MembershipHistory
        {
            Id = Guid.NewGuid(),
            MembershipId = membership.Id,
            FromTier = membership.CurrentTier,
            ToTier = tierEnum,
            FromStatus = membership.Status,
            ToStatus = membership.Status,
            Reason = $"Override manual: {request.Reason}",
            Source = "ADMIN",
            AdminId = adminId,
            ChangedAt = now
        };
        
        _context.MembershipHistories.Add(history);
        
        membership.UpdatedAt = now;
        
        await _context.SaveChangesAsync(ct);
        
        _logger.LogInformation(
            "Override aplicado para subscriber {SubscriberId} por admin {AdminId}: {PreviousTier} -> {NewTier}",
            subscriberId, adminId, membership.CurrentTier, tierEnum);
        
        return new MembershipOverrideResponse
        {
            OverrideId = membershipOverride.Id,
            AppliedAt = now,
            ExpiresAt = expiresAt,
            PreviousTier = membership.CurrentTier.ToString(),
            NewTier = tierEnum.ToString()
        };
    }
    
    public async Task EvaluateAndUpdateMembershipAsync(Guid subscriberId, CancellationToken ct = default)
    {
        var membership = await _context.Memberships
            .Include(m => m.Overrides)
            .FirstOrDefaultAsync(m => m.SubscriberId == subscriberId, ct);
        
        if (membership == null)
        {
            _logger.LogWarning("Membership não encontrado para subscriber {SubscriberId}", subscriberId);
            return;
        }
        
        // Se há override ativo, não avaliar
        var activeOverride = membership.Overrides.FirstOrDefault(o => o.IsActive);
        if (activeOverride != null)
        {
            _logger.LogInformation(
                "Override ativo para subscriber {SubscriberId}, pulando avaliação",
                subscriberId);
            return;
        }
        
        // Construir input para Policy Engine
        var input = new PolicyEngineInput
        {
            MemberId = subscriberId,
            CurrentTier = membership.CurrentTier,
            ScoreContextual = membership.ContextualScore.HasValue ? new ScoreContextual
            {
                Value = membership.ContextualScore.Value,
                Confidence = membership.ScoreConfidence ?? 0,
                CalculatedAt = membership.ScoreCalculatedAt ?? DateTime.MinValue,
                ExpiresAt = membership.ScoreExpiresAt ?? DateTime.MinValue,
                Source = membership.ScoreSource ?? "unknown"
            } : null,
            PaymentState = new PaymentStateInput
            {
                Status = membership.Status switch
                {
                    MembershipStatus.Suspended => "suspended",
                    MembershipStatus.Grace => "grace",
                    MembershipStatus.Active => "current",
                    _ => "unknown"
                },
                LastPaidAt = membership.LastPaidAt,
                OverdueCount = membership.OverdueCount,
                ConsecutivePayments = membership.ConsecutivePayments
            },
            BehaviorSignals = new BehaviorSignalsInput
            {
                // TODO: Buscar sinais reais do banco
                // Mesma implementação necessária acima
                SuspiciousActivityCount = 0,
                FailedAuthCount = 0,
                RateLimitViolations = 0,
                ChargebackCount = 0
            },
            MembershipAgeInDays = membership.MembershipAgeInDays,
            LastTierChangeAt = await GetLastTierChangeAsync(membership.Id, ct)
        };
        
        // Executar decisão
        var decision = _policyEngine.DecideTier(input);
        
        // Registrar decisão
        var policyDecision = new PolicyDecision
        {
            Id = Guid.NewGuid(),
            MembershipId = membership.Id,
            PolicyVersion = decision.PolicyVersion,
            DecidedAt = decision.DecidedAt,
            DecidedTier = decision.Tier,
            Reason = decision.Reason,
            InputSnapshot = JsonSerializer.Serialize(input),
            OutputSnapshot = JsonSerializer.Serialize(decision),
            ValidUntil = decision.ValidUntil,
            NextReviewAt = decision.NextReviewAt,
            WasApplied = true
        };
        
        _context.PolicyDecisions.Add(policyDecision);
        
        // Atualizar membership se tier mudou
        if (membership.CurrentTier != decision.Tier)
        {
            var history = new MembershipHistory
            {
                Id = Guid.NewGuid(),
                MembershipId = membership.Id,
                FromTier = membership.CurrentTier,
                ToTier = decision.Tier,
                FromStatus = membership.Status,
                ToStatus = membership.Status,
                Reason = decision.Reason,
                Source = "POLICY_ENGINE",
                ChangedAt = decision.DecidedAt
            };
            
            _context.MembershipHistories.Add(history);
            
            membership.CurrentTier = decision.Tier;
            
            _logger.LogInformation(
                "Tier atualizado para subscriber {SubscriberId}: {FromTier} -> {ToTier} ({Reason})",
                subscriberId, history.FromTier, history.ToTier, decision.Reason);
        }
        
        membership.TierValidUntil = decision.ValidUntil;
        membership.NextReviewAt = decision.NextReviewAt;
        membership.UpdatedAt = DateTime.UtcNow;
        
        await _context.SaveChangesAsync(ct);
    }
    
    public async Task UpdatePaymentStatusAsync(Guid subscriberId, string status, CancellationToken ct = default)
    {
        var membership = await GetOrCreateMembershipAsync(subscriberId, ct);
        var now = DateTime.UtcNow;
        
        var newStatus = status switch
        {
            "RECEIVED" => MembershipStatus.Active,
            "OVERDUE" when (now - (membership.LastPaidAt ?? now)).Days < 7 => MembershipStatus.Grace,
            "OVERDUE" => MembershipStatus.Suspended,
            "CANCELLED" => MembershipStatus.Cancelled,
            _ => membership.Status
        };
        
        if (status == "RECEIVED")
        {
            membership.LastPaidAt = now;
            membership.OverdueCount = 0;
            membership.ConsecutivePayments++;
        }
        else if (status == "OVERDUE")
        {
            membership.OverdueCount++;
            membership.ConsecutivePayments = 0;
        }
        
        if (membership.Status != newStatus)
        {
            var history = new MembershipHistory
            {
                Id = Guid.NewGuid(),
                MembershipId = membership.Id,
                FromTier = membership.CurrentTier,
                ToTier = membership.CurrentTier,
                FromStatus = membership.Status,
                ToStatus = newStatus,
                Reason = $"Evento de pagamento: {status}",
                Source = "PAYMENT_EVENT",
                ChangedAt = now
            };
            
            _context.MembershipHistories.Add(history);
            membership.Status = newStatus;
            
            _logger.LogInformation(
                "Status atualizado para subscriber {SubscriberId}: {FromStatus} -> {ToStatus}",
                subscriberId, history.FromStatus, history.ToStatus);
        }
        
        membership.UpdatedAt = now;
        await _context.SaveChangesAsync(ct);
        
        // Reavaliar tier após mudança de status
        await EvaluateAndUpdateMembershipAsync(subscriberId, ct);
    }
    
    private static TierInfo GetTierInfo(MembershipTier tier)
    {
        return tier switch
        {
            MembershipTier.A => new TierInfo
            {
                Level = "A",
                Name = "Confiável",
                Description = "Acesso completo com limites elevados"
            },
            MembershipTier.B => new TierInfo
            {
                Level = "B",
                Name = "Padrão",
                Description = "Acesso padrão com limites moderados"
            },
            MembershipTier.C => new TierInfo
            {
                Level = "C",
                Name = "Restrito",
                Description = "Acesso básico com limites reduzidos"
            },
            MembershipTier.Pending => new TierInfo
            {
                Level = "Pending",
                Name = "Em Avaliação",
                Description = "Acesso limitado durante avaliação inicial"
            },
            _ => new TierInfo()
        };
    }
    
    private static string GetGenericReason(string detailedReason)
    {
        // Simplifica razões técnicas para usuário final
        if (detailedReason.Contains("Score", StringComparison.OrdinalIgnoreCase))
        {
            return "Ajuste baseado no histórico de uso";
        }
        
        if (detailedReason.Contains("Pagamento", StringComparison.OrdinalIgnoreCase))
        {
            return "Atualização de status de pagamento";
        }
        
        if (detailedReason.Contains("Override", StringComparison.OrdinalIgnoreCase))
        {
            return "Ajuste especial";
        }
        
        return "Atualização do sistema";
    }
    
    private async Task<DateTime?> GetLastTierChangeAsync(Guid membershipId, CancellationToken ct)
    {
        var lastChange = await _context.MembershipHistories
            .Where(h => h.MembershipId == membershipId && h.FromTier != h.ToTier)
            .OrderByDescending(h => h.ChangedAt)
            .FirstOrDefaultAsync(ct);
        
        return lastChange?.ChangedAt;
    }
    
    public async Task UpdateScoreFromOpenFinanceAsync(Guid subscriberId, string linkId, CancellationToken ct = default)
    {
        var membership = await GetOrCreateMembershipAsync(subscriberId, ct);
        
        try
        {
            // Obter score contextual do Open Finance
            var score = await _openFinanceService.GetContextualScoreAsync(linkId, ct);
            
            // Atualizar membership com novo score
            membership.ContextualScore = score.Value;
            membership.ScoreConfidence = score.Confidence;
            membership.ScoreCalculatedAt = score.CalculatedAt;
            membership.ScoreExpiresAt = score.ExpiresAt;
            membership.ScoreSource = score.Source;
            membership.UpdatedAt = DateTime.UtcNow;
            
            await _context.SaveChangesAsync(ct);
            
            _logger.LogInformation(
                "Score atualizado para subscriber {SubscriberId}: {Score} (confiança {Confidence})",
                subscriberId, score.Value, score.Confidence);
            
            // Reavaliar tier com novo score
            await EvaluateAndUpdateMembershipAsync(subscriberId, ct);
        }
        catch (BelvoException ex)
        {
            _logger.LogError(ex, "Erro ao atualizar score do Open Finance para subscriber {SubscriberId}", subscriberId);
            throw;
        }
    }
}
