namespace FastPixBff.Entities;

/// <summary>
/// Score privado interno (0-1000) para decisões granulares.
/// NUNCA exposto ao usuário - apenas para uso interno do sistema.
/// </summary>
public class PrivateScore
{
    public Guid Id { get; set; }
    public Guid SubscriberId { get; set; }
    
    /// <summary>
    /// Score numérico (0-1000), maior = menor risco.
    /// </summary>
    public int Score { get; set; }
    
    /// <summary>
    /// Data/hora em que o score foi calculado.
    /// </summary>
    public DateTime CalculatedAt { get; set; }
    
    /// <summary>
    /// Data/hora de expiração do score (requer recálculo).
    /// </summary>
    public DateTime ExpiresAt { get; set; }
    
    /// <summary>
    /// Fatores que contribuíram para o score em formato JSON.
    /// Usado para auditoria e debugging.
    /// </summary>
    public string FactorsJson { get; set; } = "{}";
    
    // Navigation
    public Subscriber Subscriber { get; set; } = null!;
}
