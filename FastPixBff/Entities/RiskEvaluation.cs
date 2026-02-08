namespace FastPixBff.Entities;

/// <summary>
/// Registro de auditoria de uma avaliação de risco.
/// Mantém histórico completo para rastreabilidade e compliance.
/// </summary>
public class RiskEvaluation
{
    public Guid Id { get; set; }
    public Guid SubscriberId { get; set; }
    
    /// <summary>
    /// Data/hora em que a avaliação foi realizada.
    /// </summary>
    public DateTime EvaluatedAt { get; set; }
    
    /// <summary>
    /// Nível de risco resultante da avaliação.
    /// </summary>
    public RiskLevel ResultLevel { get; set; }
    
    /// <summary>
    /// Motivo que disparou a avaliação (ex: "charge_creation", "manual_review").
    /// </summary>
    public string TriggerReason { get; set; } = string.Empty;
    
    /// <summary>
    /// Snapshot dos inputs utilizados (claims, signals) em formato JSON.
    /// </summary>
    public string InputSnapshotJson { get; set; } = "{}";
    
    /// <summary>
    /// Snapshot do output gerado (risk profile, controls) em formato JSON.
    /// </summary>
    public string OutputSnapshotJson { get; set; } = "{}";
    
    /// <summary>
    /// Versão da política utilizada na avaliação.
    /// </summary>
    public int PolicyVersion { get; set; }
    
    /// <summary>
    /// Reason codes disparados nesta avaliação, separados por vírgula.
    /// </summary>
    public string ReasonCodes { get; set; } = string.Empty;
    
    /// <summary>
    /// Score de confiança da avaliação (0-1).
    /// </summary>
    public decimal ConfidenceScore { get; set; }
    
    /// <summary>
    /// Hash da avaliação para garantir imutabilidade (audit trail).
    /// </summary>
    public string? AuditHash { get; set; }
    
    /// <summary>
    /// Hash da avaliação anterior (blockchain-like chain).
    /// </summary>
    public string? PreviousHash { get; set; }
    
    // Navigation
    public Subscriber Subscriber { get; set; } = null!;
}
