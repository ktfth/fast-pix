namespace FastPixBff.Entities;

/// <summary>
/// Sinal observável coletado de fontes externas (Open Finance) ou internas (sistema).
/// Valores são abstratos para não expor dados sensíveis.
/// </summary>
public class Signal
{
    public Guid Id { get; set; }
    public Guid SubscriberId { get; set; }
    
    /// <summary>
    /// Tipo de sinal capturado.
    /// </summary>
    public SignalType Type { get; set; }
    
    /// <summary>
    /// Fonte do sinal (Belvo, sistema interno, etc).
    /// </summary>
    public SignalSource Source { get; set; }
    
    /// <summary>
    /// Valor abstrato do sinal (não expõe dados brutos).
    /// Ex: "HIGH", "STABLE", "RANGE_5K_20K".
    /// </summary>
    public string AbstractValue { get; set; } = string.Empty;
    
    /// <summary>
    /// Data/hora em que o sinal foi capturado.
    /// </summary>
    public DateTime CapturedAt { get; set; }
    
    /// <summary>
    /// Data/hora de expiração do sinal (sinais têm validade limitada).
    /// </summary>
    public DateTime ExpiresAt { get; set; }
    
    /// <summary>
    /// Metadados adicionais em formato JSON.
    /// </summary>
    public string? MetadataJson { get; set; }
    
    /// <summary>
    /// Indica se o sinal está expirado.
    /// </summary>
    public bool IsExpired { get; set; }
    
    // Navigation
    public Subscriber Subscriber { get; set; } = null!;
}

/// <summary>
/// Tipos de sinais observáveis suportados.
/// </summary>
public enum SignalType
{
    // Sinais Financeiros (abstração via Belvo)
    /// <summary>
    /// Idade da conta bancária (em faixas).
    /// </summary>
    AccountAgeRange = 0,
    
    /// <summary>
    /// Velocidade de transações (baixa/média/alta).
    /// </summary>
    TransactionVelocity = 1,
    
    /// <summary>
    /// Estabilidade de saldo (estável/volátil).
    /// </summary>
    BalanceStability = 2,
    
    /// <summary>
    /// Utilização de crédito (em faixas).
    /// </summary>
    CreditUtilization = 3,
    
    // Sinais Sistêmicos
    /// <summary>
    /// Fingerprint do dispositivo.
    /// </summary>
    DeviceFingerprint = 10,
    
    /// <summary>
    /// Reputação do IP (baixa/média/alta).
    /// </summary>
    IpReputation = 11,
    
    /// <summary>
    /// Padrão de comportamento na sessão.
    /// </summary>
    SessionBehavior = 12,
    
    /// <summary>
    /// Padrão de acesso temporal (horários, dias da semana).
    /// </summary>
    AccessPattern = 13,
    
    // Sinais de Produto
    /// <summary>
    /// Anomalia em padrões de cobrança.
    /// </summary>
    ChargePatternAnomaly = 20,
    
    /// <summary>
    /// Taxa de reembolsos.
    /// </summary>
    RefundRate = 21,
    
    /// <summary>
    /// Histórico de disputas.
    /// </summary>
    DisputeHistory = 22
}

/// <summary>
/// Fontes de sinais observáveis.
/// </summary>
public enum SignalSource
{
    /// <summary>
    /// Open Finance via Belvo.
    /// </summary>
    BelvoOpenFinance = 0,
    
    /// <summary>
    /// Sistema interno (logs, transações).
    /// </summary>
    InternalSystem = 1,
    
    /// <summary>
    /// Analytics de dispositivo.
    /// </summary>
    DeviceAnalytics = 2,
    
    /// <summary>
    /// Inteligência de IP.
    /// </summary>
    IpIntelligence = 3
}
