namespace FastPixBff.Entities;

/// <summary>
/// Status possíveis de uma cobrança no sistema.
/// </summary>
public enum ChargeStatus
{
    Pending,
    Confirmed,
    Received,
    Overdue,
    Refunded,
    Canceled
}
