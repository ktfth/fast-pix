namespace FastPixBff.Entities;

/// <summary>
/// Perfil de risco atual de um assinante. Gera classificação semântica
/// (BAIXO/MÉDIO/ALTO/CRÍTICO) baseada em correlação entre Claims e Signals.
/// </summary>
public class RiskProfile
{
    public Guid Id { get; set; }
    public Guid SubscriberId { get; set; }
    
    /// <summary>
    /// Nível de risco semântico (BAIXO/MÉDIO/ALTO/CRÍTICO).
    /// </summary>
    public RiskLevel Level { get; set; }
    
    /// <summary>
    /// Descrição user-facing do status de risco.
    /// </summary>
    public string Description { get; set; } = string.Empty;
    
    /// <summary>
    /// Versão da política utilizada na avaliação.
    /// </summary>
    public int PolicyVersion { get; set; }
    
    /// <summary>
    /// Data/hora da avaliação.
    /// </summary>
    public DateTime EvaluatedAt { get; set; }
    
    /// <summary>
    /// Data/hora de expiração do perfil (requer reavaliação após esta data).
    /// </summary>
    public DateTime ExpiresAt { get; set; }
    
    /// <summary>
    /// Controles progressivos ativos (step-up) em formato JSON.
    /// </summary>
    public string ActiveControlsJson { get; set; } = "[]";
    
    /// <summary>
    /// Ações recomendadas para o usuário em formato JSON.
    /// </summary>
    public string RecommendedActionsJson { get; set; } = "[]";
    
    /// <summary>
    /// Reason codes internos (nunca expostos ao usuário), separados por vírgula.
    /// </summary>
    public string ReasonCodesInternal { get; set; } = string.Empty;
    
    /// <summary>
    /// Score de confiança da avaliação (0-1).
    /// </summary>
    public decimal ConfidenceScore { get; set; }
    
    /// <summary>
    /// Trace da avaliação (inputs utilizados) em formato JSON.
    /// </summary>
    public string EvaluationTraceJson { get; set; } = "{}";
    
    /// <summary>
    /// Indica se o perfil está expirado.
    /// </summary>
    public bool IsExpired { get; set; }
    
    /// <summary>
    /// Indica se o perfil foi anonimizado (LGPD/direito ao esquecimento).
    /// </summary>
    public bool IsAnonymized { get; set; }
    
    // Navigation
    public Subscriber Subscriber { get; set; } = null!;
}

/// <summary>
/// Níveis de risco semânticos para classificação de perfil.
/// </summary>
public enum RiskLevel
{
    /// <summary>
    /// Perfil consistente, sem sinais de alerta.
    /// </summary>
    BAIXO = 0,
    
    /// <summary>
    /// Pequenas inconsistências, monitoramento reforçado.
    /// </summary>
    MÉDIO = 1,
    
    /// <summary>
    /// Inconsistências relevantes, step-up necessário.
    /// </summary>
    ALTO = 2,
    
    /// <summary>
    /// Inconsistências graves, bloqueio temporário / revisão manual.
    /// </summary>
    CRÍTICO = 3
}
