namespace FastPixBff.Entities;

/// <summary>
/// Versão de política de risco com configurações e thresholds.
/// Permite versionamento determinístico e auditabilidade.
/// </summary>
public class PolicyVersion
{
    /// <summary>
    /// Número da versão da política.
    /// </summary>
    public int Version { get; set; }
    
    /// <summary>
    /// Data/hora a partir da qual esta versão está em vigor.
    /// </summary>
    public DateTime EffectiveFrom { get; set; }
    
    /// <summary>
    /// Data/hora até quando esta versão estava em vigor.
    /// </summary>
    public DateTime? EffectiveUntil { get; set; }
    
    /// <summary>
    /// Configuração da política em formato JSON.
    /// Inclui thresholds, pesos, regras, etc.
    /// </summary>
    public string ConfigurationJson { get; set; } = "{}";
    
    /// <summary>
    /// Descrição das mudanças desta versão.
    /// </summary>
    public string ChangeDescription { get; set; } = string.Empty;
    
    /// <summary>
    /// Indica se esta é a versão ativa.
    /// </summary>
    public bool IsActive { get; set; }
}
