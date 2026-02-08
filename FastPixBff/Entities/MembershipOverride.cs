namespace FastPixBff.Entities;

/// <summary>
/// Override manual de Tier aplicado por administrador.
/// Tem precedência sobre Policy Engine e expira automaticamente.
/// </summary>
public class MembershipOverride
{
    public Guid Id { get; set; }
    
    /// <summary>
    /// ID do membership.
    /// </summary>
    public Guid MembershipId { get; set; }
    
    /// <summary>
    /// Tier forçado manualmente.
    /// </summary>
    public MembershipTier OverrideTier { get; set; }
    
    /// <summary>
    /// Justificativa do override (obrigatória).
    /// Ex: "Cliente VIP - aprovação comercial", "Teste técnico".
    /// </summary>
    public string Reason { get; set; } = string.Empty;
    
    /// <summary>
    /// ID do administrador que aplicou o override.
    /// </summary>
    public string AdminId { get; set; } = string.Empty;
    
    /// <summary>
    /// Nome do administrador (para auditoria).
    /// </summary>
    public string AdminName { get; set; } = string.Empty;
    
    /// <summary>
    /// Data/hora de aplicação.
    /// </summary>
    public DateTime AppliedAt { get; set; }
    
    /// <summary>
    /// Data/hora de expiração do override.
    /// Após expiração, Policy Engine volta a atuar normalmente.
    /// </summary>
    public DateTime ExpiresAt { get; set; }
    
    /// <summary>
    /// Indica se o override foi revogado manualmente antes da expiração.
    /// </summary>
    public bool IsRevoked { get; set; }
    
    /// <summary>
    /// Data de revogação (se aplicável).
    /// </summary>
    public DateTime? RevokedAt { get; set; }
    
    /// <summary>
    /// ID do administrador que revogou (se aplicável).
    /// </summary>
    public string? RevokedBy { get; set; }
    
    /// <summary>
    /// Verifica se o override está ativo.
    /// </summary>
    public bool IsActive => !IsRevoked && DateTime.UtcNow < ExpiresAt;
    
    /// <summary>
    /// Navegação para o membership.
    /// </summary>
    public Membership Membership { get; set; } = null!;
}
