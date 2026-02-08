namespace FastPixBff.Entities;

/// <summary>
/// Prova de lastro financeiro verificada via Open Finance (Belvo).
/// Valores são abstratos (faixas) para não expor dados sensíveis.
/// </summary>
public class ProofOfReserve
{
    public Guid Id { get; set; }
    public Guid SubscriberId { get; set; }
    
    /// <summary>
    /// Claim associado (capacidade financeira declarada).
    /// </summary>
    public Guid? ClaimId { get; set; }
    
    /// <summary>
    /// Link ID do Belvo utilizado para verificação.
    /// </summary>
    public string BelvoLinkId { get; set; } = string.Empty;
    
    /// <summary>
    /// Nível de capacidade verificado (abstrato, não valor exato).
    /// </summary>
    public CapacityLevel VerifiedCapacity { get; set; }
    
    /// <summary>
    /// Data/hora da verificação.
    /// </summary>
    public DateTime VerifiedAt { get; set; }
    
    /// <summary>
    /// Data/hora até quando a verificação é válida (expira após 90 dias).
    /// </summary>
    public DateTime ValidUntil { get; set; }
    
    /// <summary>
    /// Indica se a prova ainda é válida.
    /// </summary>
    public bool IsValid { get; set; }
    
    // Navigation
    public Subscriber Subscriber { get; set; } = null!;
    public Claim? Claim { get; set; }
}

/// <summary>
/// Níveis abstratos de capacidade financeira.
/// Não expõe valores exatos, apenas faixas.
/// </summary>
public enum CapacityLevel
{
    /// <summary>
    /// Capacidade muito baixa (< R$ 1k).
    /// </summary>
    VeryLow = 0,
    
    /// <summary>
    /// Capacidade baixa (R$ 1k - R$ 5k).
    /// </summary>
    Low = 1,
    
    /// <summary>
    /// Capacidade média (R$ 5k - R$ 20k).
    /// </summary>
    Medium = 2,
    
    /// <summary>
    /// Capacidade alta (R$ 20k - R$ 100k).
    /// </summary>
    High = 3,
    
    /// <summary>
    /// Capacidade muito alta (> R$ 100k).
    /// </summary>
    VeryHigh = 4
}
