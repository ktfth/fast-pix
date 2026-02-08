namespace FastPixBff.Entities;

/// <summary>
/// Declaração feita pelo usuário sobre seu perfil ou capacidades.
/// Utilizada para correlação com sinais observáveis.
/// </summary>
public class Claim
{
    public Guid Id { get; set; }
    public Guid SubscriberId { get; set; }
    
    /// <summary>
    /// Tipo de declaração (renda, intenção de compra, etc).
    /// </summary>
    public ClaimType Type { get; set; }
    
    /// <summary>
    /// Valor da declaração em formato JSON.
    /// </summary>
    public string ValueJson { get; set; } = "{}";
    
    /// <summary>
    /// Data/hora em que a declaração foi feita.
    /// </summary>
    public DateTime DeclaredAt { get; set; }
    
    /// <summary>
    /// Data/hora em que a declaração foi verificada externamente.
    /// </summary>
    public DateTime? VerifiedAt { get; set; }
    
    /// <summary>
    /// Método de verificação utilizado (ex: "open_finance", "manual_review").
    /// </summary>
    public string? VerificationMethod { get; set; }
    
    /// <summary>
    /// Status atual da declaração.
    /// </summary>
    public ClaimStatus Status { get; set; }
    
    // Navigation
    public Subscriber Subscriber { get; set; } = null!;
}

/// <summary>
/// Tipos de declarações suportadas pelo sistema.
/// </summary>
public enum ClaimType
{
    /// <summary>
    /// Renda mensal estimada (em faixas, não valor exato).
    /// </summary>
    EstimatedMonthlyIncome = 0,
    
    /// <summary>
    /// Intenção de compra (valor e categoria).
    /// </summary>
    PurchaseIntent = 1,
    
    /// <summary>
    /// Situação profissional (CLT, PJ, autônomo, etc).
    /// </summary>
    EmploymentStatus = 2,
    
    /// <summary>
    /// Tipo de residência (própria, alugada, etc).
    /// </summary>
    ResidenceType = 3,
    
    /// <summary>
    /// Padrão de uso esperado do sistema.
    /// </summary>
    ExpectedUsagePattern = 4
}

/// <summary>
/// Status de verificação de uma declaração.
/// </summary>
public enum ClaimStatus
{
    /// <summary>
    /// Apenas declarado pelo usuário, sem verificação.
    /// </summary>
    Declared = 0,
    
    /// <summary>
    /// Verificado externamente (Open Finance, documentação, etc).
    /// </summary>
    Verified = 1,
    
    /// <summary>
    /// Invalidado por inconsistência com sinais observáveis.
    /// </summary>
    Invalidated = 2
}
