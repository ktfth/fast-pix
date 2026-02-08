namespace FastPixBff.Entities;

/// <summary>
/// Membership dinâmico do membro.
/// Combina aspecto comercial (Plan) com operacional (Tier).
/// </summary>
public class Membership
{
    public Guid Id { get; set; }
    
    /// <summary>
    /// ID do assinante/cliente.
    /// </summary>
    public Guid SubscriberId { get; set; }
    
    // ===== ASPECTO COMERCIAL =====
    
    /// <summary>
    /// Plano comercial contratado (ex: "Free", "Premium", "Enterprise").
    /// Escolhido pelo usuário no momento da adesão.
    /// </summary>
    public string Plan { get; set; } = "Free";
    
    /// <summary>
    /// Status operacional do membership em relação à cobrança e acesso.
    /// </summary>
    public MembershipStatus Status { get; set; } = MembershipStatus.Active;
    
    // ===== ASPECTO OPERACIONAL =====
    
    /// <summary>
    /// Tier atual calculado automaticamente pelo Policy Engine.
    /// Define acesso e benefícios efetivos.
    /// </summary>
    public MembershipTier CurrentTier { get; set; } = MembershipTier.Pending;
    
    /// <summary>
    /// Data até quando o Tier atual é válido.
    /// </summary>
    public DateTime TierValidUntil { get; set; }
    
    /// <summary>
    /// Próxima data de reavaliação automática.
    /// </summary>
    public DateTime NextReviewAt { get; set; }
    
    // ===== SCORE CONTEXTUAL (PRIVADO) =====
    
    /// <summary>
    /// Score contextual privado (0-100).
    /// NUNCA exposto ao usuário final.
    /// </summary>
    public decimal? ContextualScore { get; set; }
    
    /// <summary>
    /// Confiança do score (0-1).
    /// NUNCA exposto ao usuário final.
    /// </summary>
    public decimal? ScoreConfidence { get; set; }
    
    /// <summary>
    /// Data de cálculo do score.
    /// </summary>
    public DateTime? ScoreCalculatedAt { get; set; }
    
    /// <summary>
    /// Data de expiração do score (geralmente 30 dias para Belvo).
    /// </summary>
    public DateTime? ScoreExpiresAt { get; set; }
    
    /// <summary>
    /// Origem do score: "belvo", "internal", "unknown".
    /// </summary>
    public string? ScoreSource { get; set; }
    
    // ===== ESTADO DE COBRANÇA =====
    
    /// <summary>
    /// Data do último pagamento recebido.
    /// </summary>
    public DateTime? LastPaidAt { get; set; }
    
    /// <summary>
    /// Contagem de inadimplências (resets após pagamento).
    /// </summary>
    public int OverdueCount { get; set; }
    
    /// <summary>
    /// Contagem de pagamentos consecutivos em dia.
    /// </summary>
    public int ConsecutivePayments { get; set; }
    
    // ===== AUDITORIA =====
    
    /// <summary>
    /// Data de criação do membership.
    /// </summary>
    public DateTime CreatedAt { get; set; }
    
    /// <summary>
    /// Data da última atualização.
    /// </summary>
    public DateTime UpdatedAt { get; set; }
    
    /// <summary>
    /// Idade do membership em dias.
    /// </summary>
    public int MembershipAgeInDays => (DateTime.UtcNow - CreatedAt).Days;
    
    // ===== NAVEGAÇÃO =====
    
    /// <summary>
    /// Assinante/cliente proprietário do membership.
    /// </summary>
    public Subscriber Subscriber { get; set; } = null!;
    
    /// <summary>
    /// Histórico de mudanças de Tier e Status.
    /// </summary>
    public ICollection<MembershipHistory> History { get; set; } = new List<MembershipHistory>();
    
    /// <summary>
    /// Decisões do Policy Engine (auditoria).
    /// </summary>
    public ICollection<PolicyDecision> Decisions { get; set; } = new List<PolicyDecision>();
    
    /// <summary>
    /// Overrides manuais aplicados (admin).
    /// </summary>
    public ICollection<MembershipOverride> Overrides { get; set; } = new List<MembershipOverride>();
}
