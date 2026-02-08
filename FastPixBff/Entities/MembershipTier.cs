namespace FastPixBff.Entities;

/// <summary>
/// Nível operacional e dinâmico do membership.
/// Define acesso e benefícios EFETIVOS baseado em score contextual.
/// NÃO é escolhido pelo usuário.
/// </summary>
public enum MembershipTier
{
    /// <summary>
    /// Confiável - Score ≥ 75, Confidence ≥ 0.8
    /// Membro com histórico positivo, score elevado, baixo risco.
    /// </summary>
    A,

    /// <summary>
    /// Padrão - Score 50-74, Confidence ≥ 0.7
    /// Membro com histórico neutro, score médio, risco moderado.
    /// </summary>
    B,

    /// <summary>
    /// Restrito - Score &lt; 50, Confidence ≥ 0.6
    /// Membro com histórico negativo, score baixo, risco elevado.
    /// </summary>
    C,

    /// <summary>
    /// Avaliação - Score não disponível ou Confidence &lt; 0.6
    /// Score não disponível ou confiança insuficiente.
    /// </summary>
    Pending
}
