namespace FastPixBff.Entities;

/// <summary>
/// Registro de decisão do Policy Engine para auditoria.
/// Cada avaliação gera um registro, permitindo rastreabilidade completa.
/// </summary>
public class PolicyDecision
{
    public Guid Id { get; set; }
    
    /// <summary>
    /// ID do membership avaliado.
    /// </summary>
    public Guid MembershipId { get; set; }
    
    /// <summary>
    /// Versão da política aplicada (ex: "1.0.0", "1.2.0").
    /// Permite auditoria e rollback de políticas.
    /// </summary>
    public string PolicyVersion { get; set; } = "1.0.0";
    
    /// <summary>
    /// Data/hora da decisão.
    /// </summary>
    public DateTime DecidedAt { get; set; }
    
    /// <summary>
    /// Tier decidido pelo Policy Engine.
    /// </summary>
    public MembershipTier DecidedTier { get; set; }
    
    /// <summary>
    /// Justificativa da decisão (legível).
    /// Ex: "Score elevado, confiança alta", "Inadimplência prolongada".
    /// </summary>
    public string Reason { get; set; } = string.Empty;
    
    /// <summary>
    /// Snapshot do input da decisão (JSON).
    /// Permite reprodução exata da decisão.
    /// </summary>
    public string InputSnapshot { get; set; } = "{}";
    
    /// <summary>
    /// Snapshot do output da decisão (JSON).
    /// Inclui actions recomendadas.
    /// </summary>
    public string OutputSnapshot { get; set; } = "{}";
    
    /// <summary>
    /// Validade da decisão.
    /// </summary>
    public DateTime ValidUntil { get; set; }
    
    /// <summary>
    /// Próxima data de revisão recomendada.
    /// </summary>
    public DateTime NextReviewAt { get; set; }
    
    /// <summary>
    /// Indica se esta decisão foi aplicada ao membership.
    /// False se foi apenas simulação ou foi rejeitada por override.
    /// </summary>
    public bool WasApplied { get; set; } = true;
    
    /// <summary>
    /// Navegação para o membership.
    /// </summary>
    public Membership Membership { get; set; } = null!;
}
