using FastPixBff.Entities;

namespace FastPixBff.Services;

/// <summary>
/// Mensagens user-facing baseadas em nível de risco.
/// Implementa guidance semântica sem expor reason_codes.
/// </summary>
public static class RiskMessages
{
    /// <summary>
    /// Obtém mensagem user-facing para um nível de risco.
    /// </summary>
    public static string GetUserMessage(RiskLevel level) => level switch
    {
        RiskLevel.BAIXO => 
            "Seu perfil está aprovado. Todas as funcionalidades estão disponíveis.",
        
        RiskLevel.MÉDIO => 
            "Seu perfil está em revisão. Algumas funcionalidades podem estar limitadas temporariamente. " +
            "Complete seu perfil e conecte sua conta bancária para remover restrições.",
        
        RiskLevel.ALTO => 
            "Seu perfil requer verificação adicional. Conecte sua conta bancária via Open Finance e " +
            "ative autenticação em duas etapas para continuar.",
        
        RiskLevel.CRÍTICO => 
            "Seu perfil requer revisão manual. Entre em contato com o suporte para mais informações. " +
            "Funcionalidades limitadas até conclusão da revisão.",
        
        _ => "Status de perfil indisponível."
    };

    /// <summary>
    /// Obtém ações recomendadas para um nível de risco.
    /// </summary>
    public static List<string> GetRecommendedActions(RiskLevel level) => level switch
    {
        RiskLevel.BAIXO => new List<string>(),
        
        RiskLevel.MÉDIO => new List<string>
        {
            "Complete seu perfil com informações adicionais",
            "Verifique seu e-mail",
            "Conecte sua conta bancária (Open Finance)"
        },
        
        RiskLevel.ALTO => new List<string>
        {
            "Conecte sua conta bancária via Open Finance",
            "Ative autenticação em duas etapas (2FA)",
            "Entre em contato com o suporte se precisar de ajuda"
        },
        
        RiskLevel.CRÍTICO => new List<string>
        {
            "Entre em contato com o suporte",
            "Prepare documentos de identidade para verificação"
        },
        
        _ => new List<string>()
    };

    /// <summary>
    /// Obtém descrição user-facing de um tipo de controle.
    /// </summary>
    public static string GetControlDescription(ControlType type) => type switch
    {
        ControlType.RequireEmailVerification => "Verifique seu e-mail para continuar",
        ControlType.Require2FA => "Ative autenticação em duas etapas (2FA)",
        ControlType.RequireManualReview => "Seu perfil está em revisão manual",
        ControlType.LimitChargeAmount => "Limite temporário no valor das cobranças",
        ControlType.LimitChargeFrequency => "Limite temporário na frequência de cobranças",
        ControlType.RequireProofOfReserve => "Conecte sua conta bancária para verificação",
        _ => "Controle ativo"
    };

    /// <summary>
    /// Obtém explicação detalhada sobre o perfil de risco (para usuário).
    /// </summary>
    public static string ExplainRiskProfile(RiskLevel level) => level switch
    {
        RiskLevel.BAIXO => 
            "Seu perfil foi avaliado como consistente. Não há restrições ativas. " +
            "Continue utilizando o sistema normalmente.",
        
        RiskLevel.MÉDIO => 
            "Detectamos pequenas inconsistências entre seu perfil declarado e sinais observáveis. " +
            "Isso é normal e pode ser resolvido facilmente. Conecte sua conta bancária via Open Finance " +
            "para verificar suas informações automaticamente e remover quaisquer restrições.",
        
        RiskLevel.ALTO => 
            "Detectamos inconsistências relevantes que requerem verificação adicional para sua segurança " +
            "e a de outros usuários. Conecte sua conta bancária via Open Finance e ative autenticação " +
            "em duas etapas (2FA) para remover as restrições aplicadas.",
        
        RiskLevel.CRÍTICO => 
            "Seu perfil requer revisão manual devido a inconsistências graves detectadas. " +
            "Isso pode acontecer por diversos motivos e não significa necessariamente que há algo errado. " +
            "Entre em contato com nosso suporte para resolver a situação. Funcionalidades estarão " +
            "limitadas até a conclusão da revisão.",
        
        _ => "Não foi possível avaliar seu perfil no momento. Tente novamente mais tarde."
    };
}
