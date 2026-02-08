namespace FastPixBff.Entities;

/// <summary>
/// Estado operacional do membership em relação à cobrança e acesso.
/// </summary>
public enum MembershipStatus
{
    /// <summary>
    /// Membership ativo, pagamento em dia. Acesso completo conforme Tier.
    /// </summary>
    Active,

    /// <summary>
    /// Pagamento atrasado há menos de 7 dias. Acesso reduzido (degradação suave).
    /// </summary>
    Grace,

    /// <summary>
    /// Membership pausado pelo usuário. Acesso somente-leitura básico.
    /// </summary>
    Paused,

    /// <summary>
    /// Inadimplência prolongada (>7 dias). Acesso bloqueado.
    /// </summary>
    Suspended,

    /// <summary>
    /// Membership cancelado. Nenhum acesso.
    /// </summary>
    Cancelled
}
