namespace FastPixBff.Entities;

/// <summary>
/// Controle progressivo ativo aplicado a um assinante.
/// Representa step-up de segurança baseado em nível de risco.
/// </summary>
public class ActiveControl
{
    public Guid Id { get; set; }
    public Guid SubscriberId { get; set; }
    
    /// <summary>
    /// Identificador único do controle (ex: "require_2fa", "limit_amount").
    /// </summary>
    public string ControlId { get; set; } = string.Empty;
    
    /// <summary>
    /// Tipo de controle aplicado.
    /// </summary>
    public ControlType Type { get; set; }
    
    /// <summary>
    /// Parâmetros do controle em formato JSON.
    /// Ex: {"max_amount": 500, "max_per_day": 5}
    /// </summary>
    public string ParametersJson { get; set; } = "{}";
    
    /// <summary>
    /// Data/hora em que o controle foi aplicado.
    /// </summary>
    public DateTime AppliedAt { get; set; }
    
    /// <summary>
    /// Data/hora em que o controle foi removido (step-down).
    /// </summary>
    public DateTime? RemovedAt { get; set; }
    
    /// <summary>
    /// Indica se o controle está ativo.
    /// </summary>
    public bool IsActive { get; set; }
    
    // Navigation
    public Subscriber Subscriber { get; set; } = null!;
}

/// <summary>
/// Tipos de controles progressivos (step-up / step-down).
/// </summary>
public enum ControlType
{
    // Step-Up (aumenta fricção)
    /// <summary>
    /// Requer verificação de e-mail.
    /// </summary>
    RequireEmailVerification = 0,
    
    /// <summary>
    /// Requer autenticação em duas etapas (2FA).
    /// </summary>
    Require2FA = 1,
    
    /// <summary>
    /// Requer revisão manual antes de prosseguir.
    /// </summary>
    RequireManualReview = 2,
    
    /// <summary>
    /// Limita valor máximo de cobrança.
    /// </summary>
    LimitChargeAmount = 3,
    
    /// <summary>
    /// Limita frequência de cobranças.
    /// </summary>
    LimitChargeFrequency = 4,
    
    /// <summary>
    /// Requer prova de lastro via Open Finance.
    /// </summary>
    RequireProofOfReserve = 5,
    
    // Step-Down (reduz fricção)
    /// <summary>
    /// Remove verificação de e-mail.
    /// </summary>
    RemoveEmailVerification = 10,
    
    /// <summary>
    /// Remove limite de valor.
    /// </summary>
    RemoveAmountLimit = 11,
    
    /// <summary>
    /// Remove limite de frequência.
    /// </summary>
    RemoveFrequencyLimit = 12
}
