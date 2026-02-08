namespace FastPixBff.Entities;

/// <summary>
/// Histórico de mudanças de Tier e Status do membership.
/// Auditoria completa de todas transições.
/// </summary>
public class MembershipHistory
{
    public Guid Id { get; set; }
    
    /// <summary>
    /// ID do membership.
    /// </summary>
    public Guid MembershipId { get; set; }
    
    /// <summary>
    /// Tier anterior (null se primeira atribuição).
    /// </summary>
    public MembershipTier? FromTier { get; set; }
    
    /// <summary>
    /// Novo Tier.
    /// </summary>
    public MembershipTier ToTier { get; set; }
    
    /// <summary>
    /// Status anterior (null se primeira atribuição).
    /// </summary>
    public MembershipStatus? FromStatus { get; set; }
    
    /// <summary>
    /// Novo Status.
    /// </summary>
    public MembershipStatus ToStatus { get; set; }
    
    /// <summary>
    /// Justificativa da mudança (legível para auditoria).
    /// Ex: "Score melhorado", "Pagamento recebido", "Override manual".
    /// </summary>
    public string Reason { get; set; } = string.Empty;
    
    /// <summary>
    /// Origem da mudança: SYSTEM, ADMIN, POLICY_ENGINE, PAYMENT_EVENT.
    /// </summary>
    public string Source { get; set; } = "SYSTEM";
    
    /// <summary>
    /// ID do administrador (se Source = ADMIN).
    /// </summary>
    public string? AdminId { get; set; }
    
    /// <summary>
    /// Data/hora da mudança.
    /// </summary>
    public DateTime ChangedAt { get; set; }
    
    /// <summary>
    /// Navegação para o membership.
    /// </summary>
    public Membership Membership { get; set; } = null!;
}
