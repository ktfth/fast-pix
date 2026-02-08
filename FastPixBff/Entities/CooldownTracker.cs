namespace FastPixBff.Entities;

/// <summary>
/// Controle de cooldown para evitar ações repetidas em curto período.
/// Implementa throttling de ações de alto impacto.
/// </summary>
public class CooldownTracker
{
    public Guid Id { get; set; }
    public Guid SubscriberId { get; set; }
    
    /// <summary>
    /// Tipo de ação sendo controlada (ex: "reevaluation", "belvo_connect").
    /// </summary>
    public string ActionType { get; set; } = string.Empty;
    
    /// <summary>
    /// Data/hora da última ação realizada.
    /// </summary>
    public DateTime LastActionAt { get; set; }
    
    /// <summary>
    /// Data/hora até quando a ação está em cooldown.
    /// </summary>
    public DateTime CooldownUntil { get; set; }
    
    // Navigation
    public Subscriber Subscriber { get; set; } = null!;
}
