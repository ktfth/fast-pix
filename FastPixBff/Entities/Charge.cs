namespace FastPixBff.Entities;

/// <summary>
/// Representa uma cobrança Pix no sistema.
/// </summary>
public class Charge
{
    public Guid Id { get; set; }

    /// <summary>
    /// ID do assinante (FK).
    /// </summary>
    public Guid SubscriberId { get; set; }

    /// <summary>
    /// ID da cobrança no Asaas.
    /// </summary>
    public string? AsaasPaymentId { get; set; }

    /// <summary>
    /// Valor da cobrança.
    /// </summary>
    public decimal Amount { get; set; }

    /// <summary>
    /// Status atual da cobrança.
    /// </summary>
    public ChargeStatus Status { get; set; }

    /// <summary>
    /// Data de vencimento.
    /// </summary>
    public DateTime DueDate { get; set; }

    /// <summary>
    /// Data/hora do pagamento (quando confirmado).
    /// </summary>
    public DateTime? PaidAt { get; set; }

    /// <summary>
    /// Código Pix copia-e-cola.
    /// </summary>
    public string? PixPayload { get; set; }

    /// <summary>
    /// QR Code em Base64 (não armazenar por muito tempo - pode regenerar).
    /// </summary>
    public string? PixEncodedImage { get; set; }

    /// <summary>
    /// Data de expiração do QR Code.
    /// </summary>
    public DateTime? PixExpiresAt { get; set; }

    /// <summary>
    /// Referência externa para idempotência.
    /// </summary>
    public string? ExternalReference { get; set; }

    /// <summary>
    /// Descrição da cobrança.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Data de criação do registro.
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Data da última atualização.
    /// </summary>
    public DateTime UpdatedAt { get; set; }

    /// <summary>
    /// ID do cliente de API que criou a cobrança (auditoria).
    /// </summary>
    public string? CreatedByClientId { get; set; }

    /// <summary>
    /// IP de origem da requisição (auditoria).
    /// </summary>
    public string? OriginIpAddress { get; set; }

    /// <summary>
    /// Navegação para o assinante.
    /// </summary>
    public Subscriber Subscriber { get; set; } = null!;

    /// <summary>
    /// Histórico de mudanças de status.
    /// </summary>
    public ICollection<ChargeStatusHistory> StatusHistory { get; set; } = new List<ChargeStatusHistory>();
}

/// <summary>
/// Histórico de mudanças de status de uma cobrança (auditoria).
/// </summary>
public class ChargeStatusHistory
{
    public Guid Id { get; set; }
    public Guid ChargeId { get; set; }
    public ChargeStatus FromStatus { get; set; }
    public ChargeStatus ToStatus { get; set; }
    public DateTime ChangedAt { get; set; }

    /// <summary>
    /// Origem da mudança (API, WEBHOOK, SYSTEM).
    /// </summary>
    public string Source { get; set; } = "API";

    public Charge Charge { get; set; } = null!;
}
