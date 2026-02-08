namespace FastPixBff.Services;

/// <summary>
/// Catálogo de reason codes para inconsistências de risco.
/// Códigos internos NUNCA expostos ao usuário.
/// </summary>
public static class ReasonCodeCatalog
{
    // ========== Inconsistências Econômicas (ECO) ==========
    
    /// <summary>
    /// Renda declarada inconsistente com saldo médio observado.
    /// Severidade: Média
    /// </summary>
    public const string ECO_001 = "ECO_001";
    
    /// <summary>
    /// Valor de cobrança desproporcional à capacidade estimada.
    /// Severidade: Alta
    /// </summary>
    public const string ECO_002 = "ECO_002";
    
    /// <summary>
    /// Padrão de transações incompatível com perfil declarado.
    /// Severidade: Média
    /// </summary>
    public const string ECO_003 = "ECO_003";
    
    /// <summary>
    /// Idade de conta bancária muito recente para renda declarada.
    /// Severidade: Média
    /// </summary>
    public const string ECO_004 = "ECO_004";
    
    /// <summary>
    /// Utilização de crédito extrema vs capacidade declarada.
    /// Severidade: Alta
    /// </summary>
    public const string ECO_005 = "ECO_005";

    // ========== Abuso de Produto (ABU) ==========
    
    /// <summary>
    /// Velocidade de criação de cobranças suspeita.
    /// Severidade: Média
    /// </summary>
    public const string ABU_001 = "ABU_001";
    
    /// <summary>
    /// Taxa de reembolso acima do threshold.
    /// Severidade: Alta
    /// </summary>
    public const string ABU_002 = "ABU_002";
    
    /// <summary>
    /// Múltiplas disputas em período curto.
    /// Severidade: Crítica
    /// </summary>
    public const string ABU_003 = "ABU_003";
    
    /// <summary>
    /// Padrão de teste de limites detectado.
    /// Severidade: Média
    /// </summary>
    public const string ABU_004 = "ABU_004";
    
    /// <summary>
    /// Uso de dispositivos descartáveis (fingerprint).
    /// Severidade: Média
    /// </summary>
    public const string ABU_005 = "ABU_005";

    // ========== Colisões de Perfil (COL) ==========
    
    /// <summary>
    /// Múltiplas identidades associadas ao mesmo dispositivo.
    /// Severidade: Alta
    /// </summary>
    public const string COL_001 = "COL_001";
    
    /// <summary>
    /// IP compartilhado com perfis de risco elevado.
    /// Severidade: Média
    /// </summary>
    public const string COL_002 = "COL_002";
    
    /// <summary>
    /// Padrão de acesso inconsistente com perfil declarado.
    /// Severidade: Baixa
    /// </summary>
    public const string COL_003 = "COL_003";
    
    /// <summary>
    /// Geolocalização incompatível com declarações.
    /// Severidade: Média
    /// </summary>
    public const string COL_004 = "COL_004";
    
    /// <summary>
    /// Biometria comportamental divergente (typing pattern).
    /// Severidade: Baixa
    /// </summary>
    public const string COL_005 = "COL_005";

    /// <summary>
    /// Verifica se um código é de severidade crítica.
    /// </summary>
    public static bool IsCritical(string code) => code == ABU_003;

    /// <summary>
    /// Verifica se um código é de severidade alta.
    /// </summary>
    public static bool IsHigh(string code) => code switch
    {
        ECO_002 or ECO_005 or ABU_002 or COL_001 => true,
        _ => false
    };

    /// <summary>
    /// Verifica se um código é de severidade média.
    /// </summary>
    public static bool IsMedium(string code) => code switch
    {
        ECO_001 or ECO_003 or ECO_004 or
        ABU_001 or ABU_004 or ABU_005 or
        COL_002 or COL_004 => true,
        _ => false
    };

    /// <summary>
    /// Verifica se um código é de severidade baixa.
    /// </summary>
    public static bool IsLow(string code) => code switch
    {
        COL_003 or COL_005 => true,
        _ => false
    };

    /// <summary>
    /// Obtém descrição interna de um código (para logs/auditoria).
    /// </summary>
    public static string GetDescription(string code) => code switch
    {
        ECO_001 => "Renda declarada inconsistente com saldo médio observado",
        ECO_002 => "Valor de cobrança desproporcional à capacidade estimada",
        ECO_003 => "Padrão de transações incompatível com perfil declarado",
        ECO_004 => "Idade de conta bancária muito recente para renda declarada",
        ECO_005 => "Utilização de crédito extrema vs capacidade declarada",
        
        ABU_001 => "Velocidade de criação de cobranças suspeita",
        ABU_002 => "Taxa de reembolso acima do threshold",
        ABU_003 => "Múltiplas disputas em período curto",
        ABU_004 => "Padrão de teste de limites detectado",
        ABU_005 => "Uso de dispositivos descartáveis (fingerprint)",
        
        COL_001 => "Múltiplas identidades associadas ao mesmo dispositivo",
        COL_002 => "IP compartilhado com perfis de risco elevado",
        COL_003 => "Padrão de acesso inconsistente com perfil declarado",
        COL_004 => "Geolocalização incompatível com declarações",
        COL_005 => "Biometria comportamental divergente (typing pattern)",
        
        _ => "Unknown reason code"
    };

    /// <summary>
    /// Obtém peso de penalização para cálculo de score.
    /// </summary>
    public static int GetPenalty(string code) => code switch
    {
        ABU_003 => 500, // Crítico
        ECO_002 or ECO_005 or ABU_002 or COL_001 => 300, // Alto
        ECO_001 or ECO_003 or ECO_004 or ABU_001 or ABU_004 or ABU_005 or COL_002 or COL_004 => 100, // Médio
        COL_003 or COL_005 => 50, // Baixo
        _ => 0
    };

    /// <summary>
    /// Lista todos os códigos de razão disponíveis.
    /// </summary>
    public static IReadOnlyList<string> AllCodes => new[]
    {
        ECO_001, ECO_002, ECO_003, ECO_004, ECO_005,
        ABU_001, ABU_002, ABU_003, ABU_004, ABU_005,
        COL_001, COL_002, COL_003, COL_004, COL_005
    };
}
