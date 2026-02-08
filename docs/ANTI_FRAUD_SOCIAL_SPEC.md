# Anti-Fraude Social - Especificação Técnica

## 1. Definição do Módulo e Limites Éticos

### 1.1 Definição

Módulo de detecção de **inconsistências narrativas** (soft fraud / narrative risk) que correlaciona:
- **Claims**: declarações do usuário (perfil, intenção de compra, capacidade declarada)
- **Signals**: sinais observáveis (financeiros abstratos, sistêmicos, comportamentais)

**Saída**: Risk Profile semântico (BAIXO/MÉDIO/ALTO/CRÍTICO) para orientar controles progressivos.

### 1.2 Limites Éticos Obrigatórios

**O sistema NÃO:**
- Acusa crime ou rotula usuário como "fraudador"
- Expõe renda, extratos, transações ou sinais financeiros detalhados
- Toma decisões automatizadas irreversíveis
- Implementa "pena eterna" - todos os riscos expiram

**O sistema SIM:**
- Gera classificações semânticas com expiração
- Permite reavaliação contínua
- Registra auditoria completa e determinística
- Implementa controles reversíveis (step-up/step-down)
- Oferece ao usuário apenas guidance semântica sem exposição de reason_codes

### 1.3 Princípios Operacionais

1. **Transparência Calibrada**: usuário sabe que há avaliação, mas não vê a lógica interna
2. **Não-Punição**: controles são preventivos, não punitivos
3. **Reversibilidade**: todo estado pode ser revertido ou expirado
4. **Determinismo**: mesmos inputs geram mesmos outputs (versionamento)
5. **Auditabilidade**: toda decisão é rastreável

---

## 2. Objetos: Claims, Signals, Risk Profile

### 2.1 Claims (Declarações do Usuário)

Informações declaradas pelo usuário ao se cadastrar ou realizar operações.

```csharp
public class Claim
{
    public Guid Id { get; set; }
    public Guid SubscriberId { get; set; }
    public ClaimType Type { get; set; }
    public string Value { get; set; } // JSON serializado
    public DateTime DeclaredAt { get; set; }
    public DateTime? VerifiedAt { get; set; }
    public string? VerificationMethod { get; set; }
    public ClaimStatus Status { get; set; }
}

public enum ClaimType
{
    EstimatedMonthlyIncome,    // Renda mensal estimada (faixas)
    PurchaseIntent,            // Intenção de compra (valor, categoria)
    EmploymentStatus,          // Situação profissional
    ResidenceType,             // Tipo de residência
    ExpectedUsagePattern       // Padrão de uso esperado
}

public enum ClaimStatus
{
    Declared,      // Apenas declarado
    Verified,      // Verificado externamente
    Invalidated    // Invalidado por inconsistência
}
```

### 2.2 Signals (Evidências Observáveis)

Sinais coletados de fontes externas (Open Finance) e internas (sistema).

```csharp
public class Signal
{
    public Guid Id { get; set; }
    public Guid SubscriberId { get; set; }
    public SignalType Type { get; set; }
    public SignalSource Source { get; set; }
    public string AbstractValue { get; set; } // Valor abstrato (não expõe dados brutos)
    public DateTime CapturedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public string? Metadata { get; set; } // JSON com contexto adicional
}

public enum SignalType
{
    // Sinais Financeiros (abstração via Belvo)
    AccountAgeRange,           // Idade da conta bancária (faixas)
    TransactionVelocity,       // Velocidade de transações (baixa/média/alta)
    BalanceStability,          // Estabilidade de saldo (estável/volátil)
    CreditUtilization,         // Utilização de crédito (faixas)
    
    // Sinais Sistêmicos
    DeviceFingerprint,         // Fingerprint do dispositivo
    IpReputation,              // Reputação do IP
    SessionBehavior,           // Padrão de comportamento na sessão
    AccessPattern,             // Padrão de acesso temporal
    
    // Sinais de Produto
    ChargePatternAnomaly,      // Anomalia em padrões de cobrança
    RefundRate,                // Taxa de reembolsos
    DisputeHistory             // Histórico de disputas
}

public enum SignalSource
{
    BelvoOpenFinance,
    InternalSystem,
    DeviceAnalytics,
    IpIntelligence
}
```

### 2.3 Risk Profile (Saída)

Perfil de risco gerado a partir da correlação entre Claims e Signals.

```csharp
public class RiskProfile
{
    public Guid Id { get; set; }
    public Guid SubscriberId { get; set; }
    
    // Classificação Semântica
    public RiskLevel Level { get; set; }
    public string Description { get; set; } // Texto user-facing
    
    // Metadata de Controle
    public int PolicyVersion { get; set; }
    public DateTime EvaluatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    
    // Controles Progressivos
    public List<string> ActiveControls { get; set; } // step-up aplicados
    public List<string> RecommendedActions { get; set; } // sugestões user-facing
    
    // Auditoria (interno)
    public string ReasonCodesInternal { get; set; } // CSV de reason_codes
    public decimal ConfidenceScore { get; set; } // 0-1
    public string EvaluationTrace { get; set; } // JSON com inputs usados
}

public enum RiskLevel
{
    BAIXO,      // Perfil consistente, sem sinais de alerta
    MÉDIO,      // Pequenas inconsistências, monitoramento reforçado
    ALTO,       // Inconsistências relevantes, step-up necessário
    CRÍTICO     // Inconsistências graves, bloqueio temporário
}
```

---

## 3. Taxonomia de Reason Codes (Internos)

Códigos de razão usados **internamente** para auditoria e refinamento. **Nunca expostos ao usuário**.

### 3.1 Inconsistências Econômicas

| Code | Descrição | Severidade |
|------|-----------|------------|
| `ECO_001` | Renda declarada inconsistente com saldo médio observado | Média |
| `ECO_002` | Valor de cobrança desproporcional à capacidade estimada | Alta |
| `ECO_003` | Padrão de transações incompatível com perfil declarado | Média |
| `ECO_004` | Idade de conta bancária muito recente para renda declarada | Média |
| `ECO_005` | Utilização de crédito extrema vs capacidade declarada | Alta |

### 3.2 Abuso de Produto

| Code | Descrição | Severidade |
|------|-----------|------------|
| `ABU_001` | Velocidade de criação de cobranças suspeita | Média |
| `ABU_002` | Taxa de reembolso acima do threshold | Alta |
| `ABU_003` | Múltiplas disputas em período curto | Crítica |
| `ABU_004` | Padrão de teste de limites detectado | Média |
| `ABU_005` | Uso de dispositivos descartáveis (fingerprint) | Média |

### 3.3 Colisões de Perfil

| Code | Descrição | Severidade |
|------|-----------|------------|
| `COL_001` | Múltiplas identidades associadas ao mesmo dispositivo | Alta |
| `COL_002` | IP compartilhado com perfis de risco elevado | Média |
| `COL_003` | Padrão de acesso inconsistente com perfil declarado | Baixa |
| `COL_004` | Geolocalização incompatível com declarações | Média |
| `COL_005` | Biometria comportamental divergente (typing pattern) | Baixa |

### 3.4 Mapeamento Reason Code → Risk Level

```csharp
public static class RiskMapping
{
    public static RiskLevel CalculateRiskLevel(List<string> reasonCodes)
    {
        int criticalCount = reasonCodes.Count(c => IsCritical(c));
        int highCount = reasonCodes.Count(c => IsHigh(c));
        int mediumCount = reasonCodes.Count(c => IsMedium(c));
        
        if (criticalCount >= 1) return RiskLevel.CRÍTICO;
        if (highCount >= 2 || (highCount >= 1 && mediumCount >= 2)) return RiskLevel.ALTO;
        if (mediumCount >= 3 || highCount >= 1) return RiskLevel.MÉDIO;
        return RiskLevel.BAIXO;
    }
    
    private static bool IsCritical(string code) => 
        code.StartsWith("ABU_003");
    
    private static bool IsHigh(string code) => 
        code.StartsWith("ECO_002") || code.StartsWith("ECO_005") || 
        code.StartsWith("ABU_002") || code.StartsWith("COL_001");
    
    private static bool IsMedium(string code) => 
        code.StartsWith("ECO_") || code.StartsWith("ABU_001") || 
        code.StartsWith("ABU_004") || code.StartsWith("ABU_005") ||
        code.StartsWith("COL_");
}
```

---

## 4. Policy Engine: Inputs, Outputs, Versionamento e Ações Progressivas

### 4.1 Inputs do Policy Engine

```csharp
public class RiskEvaluationInput
{
    public Guid SubscriberId { get; set; }
    public List<Claim> Claims { get; set; }
    public List<Signal> Signals { get; set; }
    public RiskProfile? CurrentRiskProfile { get; set; } // Perfil anterior (histerese)
    public string? TriggerEvent { get; set; } // Ex: "charge_creation", "manual_review"
}
```

### 4.2 Outputs do Policy Engine

```csharp
public class RiskEvaluationOutput
{
    public RiskProfile RiskProfile { get; set; }
    public List<string> TriggeredReasonCodes { get; set; }
    public List<ProgressiveControl> AppliedControls { get; set; }
    public DateTime NextEvaluationAt { get; set; }
}

public class ProgressiveControl
{
    public string ControlId { get; set; }
    public ControlType Type { get; set; }
    public string Description { get; set; } // User-facing
    public Dictionary<string, object> Parameters { get; set; }
}

public enum ControlType
{
    // Step-Up (aumenta fricção)
    RequireEmailVerification,
    Require2FA,
    RequireManualReview,
    LimitChargeAmount,
    LimitChargeFrequency,
    RequireProofOfReserve,
    
    // Step-Down (reduz fricção)
    RemoveEmailVerification,
    RemoveAmountLimit,
    RemoveFrequencyLimit
}
```

### 4.3 Versionamento de Políticas

```csharp
public class PolicyVersion
{
    public int Version { get; set; }
    public DateTime EffectiveFrom { get; set; }
    public string ConfigurationJson { get; set; } // Thresholds, pesos, regras
    public string ChangeDescription { get; set; }
}

// Exemplo de configuração versionada
public class PolicyConfiguration
{
    public int Version { get; set; } = 1;
    
    public Dictionary<string, decimal> ReasonCodeWeights { get; set; } = new()
    {
        { "ECO_001", 0.3m },
        { "ECO_002", 0.7m },
        { "ABU_003", 1.0m }
    };
    
    public Dictionary<string, int> ExpirationDays { get; set; } = new()
    {
        { "BAIXO", 90 },
        { "MÉDIO", 30 },
        { "ALTO", 15 },
        { "CRÍTICO", 7 }
    };
    
    public decimal ConfidenceThreshold { get; set; } = 0.6m;
}
```

### 4.4 Ações Progressivas (Step-Up / Step-Down)

**Step-Up (aumenta controle à medida que risco aumenta):**

- **BAIXO → MÉDIO**: Email verification + log de transações
- **MÉDIO → ALTO**: 2FA obrigatório + limite de valor (ex: R$ 500)
- **ALTO → CRÍTICO**: Revisão manual obrigatória + limite severo (ex: R$ 100) + cooldown 24h

**Step-Down (reduz controle à medida que risco diminui):**

- **CRÍTICO → ALTO**: Remove revisão manual obrigatória após 30 dias de consistência
- **ALTO → MÉDIO**: Remove 2FA obrigatório após 60 dias sem alertas
- **MÉDIO → BAIXO**: Remove limites após 90 dias de perfil consistente

**Lógica de Aplicação:**

```csharp
public List<ProgressiveControl> DetermineControls(RiskLevel level)
{
    return level switch
    {
        RiskLevel.BAIXO => new List<ProgressiveControl>(),
        
        RiskLevel.MÉDIO => new List<ProgressiveControl>
        {
            new() { ControlId = "email_verify", Type = ControlType.RequireEmailVerification },
            new() { ControlId = "enhanced_log", Type = ControlType.LimitChargeFrequency, 
                    Parameters = new() { {"max_per_day", 10} } }
        },
        
        RiskLevel.ALTO => new List<ProgressiveControl>
        {
            new() { ControlId = "require_2fa", Type = ControlType.Require2FA },
            new() { ControlId = "limit_amount", Type = ControlType.LimitChargeAmount,
                    Parameters = new() { {"max_amount", 500} } },
            new() { ControlId = "limit_freq", Type = ControlType.LimitChargeFrequency,
                    Parameters = new() { {"max_per_day", 5} } }
        },
        
        RiskLevel.CRÍTICO => new List<ProgressiveControl>
        {
            new() { ControlId = "manual_review", Type = ControlType.RequireManualReview },
            new() { ControlId = "severe_limit", Type = ControlType.LimitChargeAmount,
                    Parameters = new() { {"max_amount", 100} } },
            new() { ControlId = "cooldown", Type = ControlType.LimitChargeFrequency,
                    Parameters = new() { {"max_per_day", 1}, {"cooldown_hours", 24} } },
            new() { ControlId = "proof_reserve", Type = ControlType.RequireProofOfReserve }
        },
        
        _ => new List<ProgressiveControl>()
    };
}
```

---

## 5. Ciclo de Vida do Risco: Expiração, Reavaliação, Histerese e Cooldown

### 5.1 Expiração de Risk Profile

Todo Risk Profile possui `ExpiresAt`. Após expiração:
1. Sistema marca perfil como `Expired`
2. Nova avaliação é disparada automaticamente
3. Se não houver novos sinais, risco tende a decair para nível inferior

```csharp
public class RiskLifecycleService
{
    public async Task<bool> IsExpired(RiskProfile profile)
    {
        return profile.ExpiresAt <= DateTime.UtcNow;
    }
    
    public DateTime CalculateExpirationDate(RiskLevel level)
    {
        var days = level switch
        {
            RiskLevel.BAIXO => 90,
            RiskLevel.MÉDIO => 30,
            RiskLevel.ALTO => 15,
            RiskLevel.CRÍTICO => 7,
            _ => 30
        };
        
        return DateTime.UtcNow.AddDays(days);
    }
}
```

### 5.2 Reavaliação

**Triggers de Reavaliação:**
1. Expiração natural do Risk Profile
2. Novo Signal capturado (Open Finance, behavior)
3. Novo Claim declarado pelo usuário
4. Evento significativo (ex: disputa, refund)
5. Solicitação manual do admin

```csharp
public async Task<RiskProfile> TriggerReevaluation(
    Guid subscriberId, 
    string triggerReason)
{
    var input = await PrepareEvaluationInput(subscriberId, triggerReason);
    var output = await _policyEngine.EvaluateAsync(input);
    
    // Salva novo profile
    await _context.RiskProfiles.AddAsync(output.RiskProfile);
    
    // Registra avaliação para auditoria
    await _context.RiskEvaluations.AddAsync(new RiskEvaluation
    {
        SubscriberId = subscriberId,
        TriggerReason = triggerReason,
        InputSnapshot = JsonSerializer.Serialize(input),
        OutputSnapshot = JsonSerializer.Serialize(output),
        EvaluatedAt = DateTime.UtcNow
    });
    
    await _context.SaveChangesAsync();
    return output.RiskProfile;
}
```

### 5.3 Histerese (Evita Oscilações)

Para evitar que o risco oscile rapidamente entre níveis:

```csharp
public class HysteresisConfig
{
    public int MinDaysBetweenLevelChange { get; set; } = 7;
    public decimal UpliftThreshold { get; set; } = 0.8m; // Precisa de 80% confiança para subir
    public decimal DowngradeThreshold { get; set; } = 0.4m; // Pode descer com 40%
}

public RiskLevel ApplyHysteresis(
    RiskLevel currentLevel,
    RiskLevel calculatedLevel,
    decimal confidence,
    DateTime lastLevelChangeAt)
{
    var daysSinceChange = (DateTime.UtcNow - lastLevelChangeAt).Days;
    
    // Se mudou recentemente, mantém nível atual
    if (daysSinceChange < _config.MinDaysBetweenLevelChange)
        return currentLevel;
    
    // Se nível subiu, exige alta confiança
    if (calculatedLevel > currentLevel && confidence < _config.UpliftThreshold)
        return currentLevel;
    
    // Se nível desceu, permite com menor confiança
    if (calculatedLevel < currentLevel && confidence < _config.DowngradeThreshold)
        return currentLevel;
    
    return calculatedLevel;
}
```

### 5.4 Cooldown (Throttling de Ações)

Após ação de alto impacto (ex: bloqueio), período de cooldown antes de nova ação:

```csharp
public class CooldownTracker
{
    public Guid SubscriberId { get; set; }
    public string ActionType { get; set; }
    public DateTime LastActionAt { get; set; }
    public DateTime CooldownUntil { get; set; }
}

public async Task<bool> CanTakeAction(
    Guid subscriberId, 
    string actionType)
{
    var tracker = await _context.CooldownTrackers
        .FirstOrDefaultAsync(c => 
            c.SubscriberId == subscriberId && 
            c.ActionType == actionType);
    
    if (tracker == null) return true;
    
    return DateTime.UtcNow >= tracker.CooldownUntil;
}

public async Task SetCooldown(
    Guid subscriberId,
    string actionType,
    int hours)
{
    var tracker = new CooldownTracker
    {
        SubscriberId = subscriberId,
        ActionType = actionType,
        LastActionAt = DateTime.UtcNow,
        CooldownUntil = DateTime.UtcNow.AddHours(hours)
    };
    
    await _context.CooldownTrackers.AddAsync(tracker);
    await _context.SaveChangesAsync();
}
```

---

## 6. Integração com Membership Dinâmico, Score Privado e Prova de Lastro

### 6.1 Membership Dinâmico

Risk Level influencia nível de acesso do usuário:

```csharp
public class MembershipTier
{
    public string TierId { get; set; }
    public string Name { get; set; }
    public RiskLevel MaxAllowedRisk { get; set; }
    public decimal MaxChargeAmount { get; set; }
    public int MaxChargesPerDay { get; set; }
}

// Exemplo de tiers
var tiers = new List<MembershipTier>
{
    new() { TierId = "basic", Name = "Básico", 
            MaxAllowedRisk = RiskLevel.MÉDIO,
            MaxChargeAmount = 1000, MaxChargesPerDay = 10 },
    
    new() { TierId = "premium", Name = "Premium",
            MaxAllowedRisk = RiskLevel.ALTO,
            MaxChargeAmount = 5000, MaxChargesPerDay = 50 },
    
    new() { TierId = "enterprise", Name = "Enterprise",
            MaxAllowedRisk = RiskLevel.CRÍTICO, // Com revisão manual
            MaxChargeAmount = 50000, MaxChargesPerDay = 500 }
};
```

### 6.2 Score Privado (não exposto)

Score interno (0-1000) para decisões granulares. **Nunca exposto ao usuário**.

```csharp
public class PrivateScore
{
    public Guid SubscriberId { get; set; }
    public int Score { get; set; } // 0-1000
    public DateTime CalculatedAt { get; set; }
    public string FactorsJson { get; set; } // Fatores que contribuíram
    
    public RiskLevel ToRiskLevel() => Score switch
    {
        >= 800 => RiskLevel.BAIXO,
        >= 500 => RiskLevel.MÉDIO,
        >= 200 => RiskLevel.ALTO,
        _ => RiskLevel.CRÍTICO
    };
}

public async Task<PrivateScore> CalculatePrivateScore(Guid subscriberId)
{
    var claims = await GetClaims(subscriberId);
    var signals = await GetActiveSignals(subscriberId);
    var reasonCodes = await EvaluateReasonCodes(claims, signals);
    
    // Lógica de scoring (simplificada)
    int score = 1000;
    
    foreach (var code in reasonCodes)
    {
        score -= GetPenalty(code);
    }
    
    score = Math.Max(0, Math.Min(1000, score));
    
    return new PrivateScore
    {
        SubscriberId = subscriberId,
        Score = score,
        CalculatedAt = DateTime.UtcNow,
        FactorsJson = JsonSerializer.Serialize(reasonCodes)
    };
}

private int GetPenalty(string code) => code switch
{
    var c when c.StartsWith("ABU_003") => 500, // Crítico
    var c when c.StartsWith("ECO_002") => 300, // Alto
    var c when c.StartsWith("ECO_005") => 300,
    var c when c.StartsWith("ABU_002") => 250,
    var c when c.StartsWith("COL_001") => 250,
    _ => 100 // Médio
};
```

### 6.3 Prova de Lastro (Belvo Integration)

Integração com Belvo para validação de capacidade financeira abstrata:

```csharp
public class ProofOfReserve
{
    public Guid SubscriberId { get; set; }
    public Guid ClaimId { get; set; } // Claim de capacidade financeira
    public string BelvoLinkId { get; set; }
    
    // Sinais abstratos (não expõe valores reais)
    public CapacityLevel VerifiedCapacity { get; set; }
    public DateTime VerifiedAt { get; set; }
    public DateTime ValidUntil { get; set; }
}

public enum CapacityLevel
{
    VeryLow,    // < R$ 1k
    Low,        // R$ 1k - R$ 5k
    Medium,     // R$ 5k - R$ 20k
    High,       // R$ 20k - R$ 100k
    VeryHigh    // > R$ 100k
}

public async Task<ProofOfReserve> ValidateCapacity(
    Guid subscriberId,
    string belvoLinkId)
{
    // Chama Belvo para obter sinais abstratos
    var belvoData = await _belvoService.GetAccountBalance(belvoLinkId);
    
    // Abstrai em nível de capacidade
    var capacity = AbstractCapacity(belvoData.AverageBalance);
    
    var proof = new ProofOfReserve
    {
        SubscriberId = subscriberId,
        BelvoLinkId = belvoLinkId,
        VerifiedCapacity = capacity,
        VerifiedAt = DateTime.UtcNow,
        ValidUntil = DateTime.UtcNow.AddDays(90) // Expira em 90 dias
    };
    
    await _context.ProofOfReserves.AddAsync(proof);
    
    // Cria Signal abstrato
    await CreateSignal(subscriberId, SignalType.BalanceStability, capacity.ToString());
    
    await _context.SaveChangesAsync();
    return proof;
}

private CapacityLevel AbstractCapacity(decimal averageBalance) => averageBalance switch
{
    < 1000 => CapacityLevel.VeryLow,
    < 5000 => CapacityLevel.Low,
    < 20000 => CapacityLevel.Medium,
    < 100000 => CapacityLevel.High,
    _ => CapacityLevel.VeryHigh
};
```

---

## 7. Contratos Mínimos de API (Membro + Admin) e Exibição ao Usuário

### 7.1 API Membro (User-Facing)

**Endpoint: GET /api/risk/my-profile**

Retorna perfil de risco do usuário **sem expor reason_codes ou dados sensíveis**.

```json
{
  "riskLevel": "MÉDIO",
  "description": "Seu perfil está em revisão. Algumas funcionalidades podem estar limitadas.",
  "evaluatedAt": "2026-02-08T20:00:00Z",
  "nextReviewAt": "2026-03-10T20:00:00Z",
  "activeControls": [
    {
      "type": "email_verification",
      "description": "Verifique seu e-mail para continuar"
    },
    {
      "type": "limit_amount",
      "description": "Limite temporário de R$ 500 por cobrança"
    }
  ],
  "recommendedActions": [
    "Complete seu perfil",
    "Verifique seu e-mail",
    "Conecte sua conta bancária (Open Finance)"
  ]
}
```

**Endpoint: POST /api/risk/verify-capacity**

Usuário conecta conta bancária via Belvo para melhorar score:

```json
// Request
{
  "belvoLinkId": "link-uuid-from-belvo"
}

// Response
{
  "verified": true,
  "message": "Capacidade financeira verificada com sucesso",
  "newRiskLevel": "BAIXO",
  "validUntil": "2026-05-08T20:00:00Z"
}
```

### 7.2 API Admin (Internal)

**Endpoint: GET /api/admin/risk/profile/{subscriberId}**

Retorna perfil completo com reason_codes para auditoria:

```json
{
  "subscriberId": "uuid",
  "riskLevel": "ALTO",
  "confidenceScore": 0.85,
  "evaluatedAt": "2026-02-08T20:00:00Z",
  "expiresAt": "2026-02-23T20:00:00Z",
  "policyVersion": 1,
  "reasonCodes": ["ECO_002", "ABU_001", "COL_002"],
  "activeControls": [
    {
      "controlId": "require_2fa",
      "type": "Require2FA",
      "appliedAt": "2026-02-08T20:00:00Z"
    }
  ],
  "evaluationTrace": {
    "claimsEvaluated": 3,
    "signalsEvaluated": 5,
    "triggeredRules": ["ECO_002: Amount 5000 > capacity Medium"]
  }
}
```

**Endpoint: POST /api/admin/risk/reevaluate/{subscriberId}**

Força reavaliação manual:

```json
// Request
{
  "reason": "manual_review_after_support_contact"
}

// Response
{
  "success": true,
  "oldRiskLevel": "ALTO",
  "newRiskLevel": "MÉDIO",
  "evaluationId": "uuid"
}
```

**Endpoint: GET /api/admin/risk/evaluations/{subscriberId}**

Lista histórico de avaliações (auditoria):

```json
[
  {
    "evaluationId": "uuid",
    "evaluatedAt": "2026-02-08T20:00:00Z",
    "riskLevel": "ALTO",
    "triggerReason": "charge_creation",
    "reasonCodes": ["ECO_002", "ABU_001"],
    "policyVersion": 1
  },
  {
    "evaluationId": "uuid",
    "evaluatedAt": "2026-01-15T10:00:00Z",
    "riskLevel": "MÉDIO",
    "triggerReason": "profile_update",
    "reasonCodes": ["ECO_001"],
    "policyVersion": 1
  }
]
```

### 7.3 Exibição ao Usuário (Guidance Semântica)

Mensagens user-facing baseadas em Risk Level:

```csharp
public static class RiskMessages
{
    public static string GetUserMessage(RiskLevel level) => level switch
    {
        RiskLevel.BAIXO => "Seu perfil está aprovado. Todas as funcionalidades estão disponíveis.",
        
        RiskLevel.MÉDIO => "Seu perfil está em revisão. Algumas funcionalidades podem estar limitadas temporariamente. Complete seu perfil e conecte sua conta bancária para remover restrições.",
        
        RiskLevel.ALTO => "Seu perfil requer verificação adicional. Conecte sua conta bancária via Open Finance e ative autenticação em duas etapas para continuar.",
        
        RiskLevel.CRÍTICO => "Seu perfil requer revisão manual. Entre em contato com o suporte para mais informações. Funcionalidades limitadas até conclusão da revisão.",
        
        _ => "Status de perfil indisponível."
    };
    
    public static List<string> GetRecommendedActions(RiskLevel level) => level switch
    {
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
}
```

---

## 8. Modelo de Dados (Alto Nível) para Estado Atual, Histórico e Auditoria

### 8.1 Entidades Principais

```csharp
// Estado Atual do Risco
public class RiskProfile
{
    public Guid Id { get; set; }
    public Guid SubscriberId { get; set; }
    public RiskLevel Level { get; set; }
    public string Description { get; set; }
    public int PolicyVersion { get; set; }
    public DateTime EvaluatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public string ActiveControlsJson { get; set; }
    public string RecommendedActionsJson { get; set; }
    public string ReasonCodesInternal { get; set; }
    public decimal ConfidenceScore { get; set; }
    public string EvaluationTraceJson { get; set; }
    public bool IsExpired { get; set; }
    
    // Navigation
    public Subscriber Subscriber { get; set; }
}

// Histórico de Avaliações (Auditoria)
public class RiskEvaluation
{
    public Guid Id { get; set; }
    public Guid SubscriberId { get; set; }
    public DateTime EvaluatedAt { get; set; }
    public RiskLevel ResultLevel { get; set; }
    public string TriggerReason { get; set; }
    public string InputSnapshotJson { get; set; }
    public string OutputSnapshotJson { get; set; }
    public int PolicyVersion { get; set; }
    public string ReasonCodes { get; set; }
    public decimal ConfidenceScore { get; set; }
    
    // Navigation
    public Subscriber Subscriber { get; set; }
}

// Claims (Declarações)
public class Claim
{
    public Guid Id { get; set; }
    public Guid SubscriberId { get; set; }
    public ClaimType Type { get; set; }
    public string ValueJson { get; set; }
    public DateTime DeclaredAt { get; set; }
    public DateTime? VerifiedAt { get; set; }
    public string? VerificationMethod { get; set; }
    public ClaimStatus Status { get; set; }
    
    // Navigation
    public Subscriber Subscriber { get; set; }
}

// Signals (Evidências)
public class Signal
{
    public Guid Id { get; set; }
    public Guid SubscriberId { get; set; }
    public SignalType Type { get; set; }
    public SignalSource Source { get; set; }
    public string AbstractValue { get; set; }
    public DateTime CapturedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public string? MetadataJson { get; set; }
    public bool IsExpired { get; set; }
    
    // Navigation
    public Subscriber Subscriber { get; set; }
}

// Controles Ativos
public class ActiveControl
{
    public Guid Id { get; set; }
    public Guid SubscriberId { get; set; }
    public string ControlId { get; set; }
    public ControlType Type { get; set; }
    public string ParametersJson { get; set; }
    public DateTime AppliedAt { get; set; }
    public DateTime? RemovedAt { get; set; }
    public bool IsActive { get; set; }
    
    // Navigation
    public Subscriber Subscriber { get; set; }
}

// Prova de Lastro
public class ProofOfReserve
{
    public Guid Id { get; set; }
    public Guid SubscriberId { get; set; }
    public Guid? ClaimId { get; set; }
    public string BelvoLinkId { get; set; }
    public CapacityLevel VerifiedCapacity { get; set; }
    public DateTime VerifiedAt { get; set; }
    public DateTime ValidUntil { get; set; }
    public bool IsValid { get; set; }
    
    // Navigation
    public Subscriber Subscriber { get; set; }
    public Claim? Claim { get; set; }
}

// Cooldown Tracker
public class CooldownTracker
{
    public Guid Id { get; set; }
    public Guid SubscriberId { get; set; }
    public string ActionType { get; set; }
    public DateTime LastActionAt { get; set; }
    public DateTime CooldownUntil { get; set; }
    
    // Navigation
    public Subscriber Subscriber { get; set; }
}

// Score Privado (interno)
public class PrivateScore
{
    public Guid Id { get; set; }
    public Guid SubscriberId { get; set; }
    public int Score { get; set; } // 0-1000
    public DateTime CalculatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public string FactorsJson { get; set; }
    
    // Navigation
    public Subscriber Subscriber { get; set; }
}

// Versões de Policy
public class PolicyVersion
{
    public int Version { get; set; }
    public DateTime EffectiveFrom { get; set; }
    public DateTime? EffectiveUntil { get; set; }
    public string ConfigurationJson { get; set; }
    public string ChangeDescription { get; set; }
    public bool IsActive { get; set; }
}
```

### 8.2 Índices e Constraints

```csharp
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    // RiskProfile
    modelBuilder.Entity<RiskProfile>()
        .HasIndex(r => r.SubscriberId);
    modelBuilder.Entity<RiskProfile>()
        .HasIndex(r => new { r.SubscriberId, r.IsExpired });
    
    // RiskEvaluation
    modelBuilder.Entity<RiskEvaluation>()
        .HasIndex(r => r.SubscriberId);
    modelBuilder.Entity<RiskEvaluation>()
        .HasIndex(r => r.EvaluatedAt);
    
    // Signal
    modelBuilder.Entity<Signal>()
        .HasIndex(s => new { s.SubscriberId, s.IsExpired });
    modelBuilder.Entity<Signal>()
        .HasIndex(s => s.ExpiresAt);
    
    // ActiveControl
    modelBuilder.Entity<ActiveControl>()
        .HasIndex(a => new { a.SubscriberId, a.IsActive });
    
    // PolicyVersion
    modelBuilder.Entity<PolicyVersion>()
        .HasKey(p => p.Version);
    modelBuilder.Entity<PolicyVersion>()
        .HasIndex(p => p.IsActive);
}
```

---

## 9. Observabilidade: Métricas, Logs/Traces e Alertas Essenciais

### 9.1 Métricas (Prometheus)

```csharp
public class RiskMetrics
{
    private readonly Counter _evaluationsTotal;
    private readonly Histogram _evaluationDuration;
    private readonly Gauge _currentRiskDistribution;
    private readonly Counter _controlsApplied;
    private readonly Counter _reasonCodesTriggered;
    
    public RiskMetrics(IMeterFactory meterFactory)
    {
        var meter = meterFactory.Create("FastPix.AntiFraud");
        
        _evaluationsTotal = meter.CreateCounter<long>(
            "risk_evaluations_total",
            description: "Total number of risk evaluations performed");
        
        _evaluationDuration = meter.CreateHistogram<double>(
            "risk_evaluation_duration_seconds",
            description: "Duration of risk evaluation in seconds");
        
        _currentRiskDistribution = meter.CreateObservableGauge(
            "risk_level_distribution",
            () => GetRiskDistribution());
        
        _controlsApplied = meter.CreateCounter<long>(
            "progressive_controls_applied_total",
            description: "Total number of progressive controls applied");
        
        _reasonCodesTriggered = meter.CreateCounter<long>(
            "reason_codes_triggered_total",
            description: "Total number of reason codes triggered");
    }
    
    public void RecordEvaluation(RiskLevel level, double duration)
    {
        _evaluationsTotal.Add(1, new KeyValuePair<string, object?>("level", level.ToString()));
        _evaluationDuration.Record(duration);
    }
    
    public void RecordControlApplied(ControlType type)
    {
        _controlsApplied.Add(1, new KeyValuePair<string, object?>("type", type.ToString()));
    }
    
    public void RecordReasonCode(string code)
    {
        _reasonCodesTriggered.Add(1, new KeyValuePair<string, object?>("code", code));
    }
    
    private IEnumerable<Measurement<int>> GetRiskDistribution()
    {
        // Query database for current distribution
        var distribution = _context.RiskProfiles
            .Where(r => !r.IsExpired)
            .GroupBy(r => r.Level)
            .Select(g => new { Level = g.Key, Count = g.Count() })
            .ToList();
        
        return distribution.Select(d => 
            new Measurement<int>(d.Count, 
                new KeyValuePair<string, object?>("level", d.Level.ToString())));
    }
}
```

### 9.2 Logs Estruturados

```csharp
public class RiskEvaluationLogger
{
    private readonly ILogger<RiskEvaluationLogger> _logger;
    
    public void LogEvaluationStarted(Guid subscriberId, string trigger)
    {
        _logger.LogInformation(
            "Risk evaluation started for subscriber {SubscriberId} triggered by {Trigger}",
            subscriberId, trigger);
    }
    
    public void LogEvaluationCompleted(
        Guid subscriberId, 
        RiskLevel level, 
        List<string> reasonCodes,
        double durationMs)
    {
        _logger.LogInformation(
            "Risk evaluation completed for subscriber {SubscriberId}: " +
            "Level={Level}, ReasonCodes={ReasonCodes}, Duration={Duration}ms",
            subscriberId, level, string.Join(",", reasonCodes), durationMs);
    }
    
    public void LogControlApplied(
        Guid subscriberId,
        ControlType controlType,
        Dictionary<string, object> parameters)
    {
        _logger.LogWarning(
            "Progressive control applied to subscriber {SubscriberId}: " +
            "Type={ControlType}, Parameters={Parameters}",
            subscriberId, controlType, JsonSerializer.Serialize(parameters));
    }
    
    public void LogHighRiskDetected(
        Guid subscriberId,
        RiskLevel level,
        List<string> reasonCodes)
    {
        _logger.LogWarning(
            "High risk level detected for subscriber {SubscriberId}: " +
            "Level={Level}, Codes={Codes}",
            subscriberId, level, string.Join(",", reasonCodes));
    }
    
    public void LogCriticalRiskDetected(
        Guid subscriberId,
        List<string> reasonCodes)
    {
        _logger.LogError(
            "CRITICAL risk level detected for subscriber {SubscriberId}: " +
            "Codes={Codes}, requires manual review",
            subscriberId, string.Join(",", reasonCodes));
    }
}
```

### 9.3 Distributed Tracing (OpenTelemetry)

```csharp
public class RiskPolicyEngine
{
    private readonly ActivitySource _activitySource;
    
    public RiskPolicyEngine()
    {
        _activitySource = new ActivitySource("FastPix.AntiFraud.PolicyEngine");
    }
    
    public async Task<RiskEvaluationOutput> EvaluateAsync(RiskEvaluationInput input)
    {
        using var activity = _activitySource.StartActivity("EvaluateRisk");
        activity?.SetTag("subscriber_id", input.SubscriberId);
        activity?.SetTag("trigger_event", input.TriggerEvent);
        
        // Step 1: Collect Claims
        using (var claimsActivity = _activitySource.StartActivity("CollectClaims"))
        {
            claimsActivity?.SetTag("count", input.Claims.Count);
            // ...
        }
        
        // Step 2: Collect Signals
        using (var signalsActivity = _activitySource.StartActivity("CollectSignals"))
        {
            signalsActivity?.SetTag("count", input.Signals.Count);
            // ...
        }
        
        // Step 3: Evaluate Reason Codes
        List<string> reasonCodes;
        using (var evalActivity = _activitySource.StartActivity("EvaluateReasonCodes"))
        {
            reasonCodes = await EvaluateReasonCodes(input.Claims, input.Signals);
            evalActivity?.SetTag("codes_triggered", reasonCodes.Count);
        }
        
        // Step 4: Calculate Risk Level
        var riskLevel = CalculateRiskLevel(reasonCodes, input.CurrentRiskProfile);
        activity?.SetTag("risk_level", riskLevel.ToString());
        
        // ...
        
        return output;
    }
}
```

### 9.4 Alertas Essenciais

```yaml
# Prometheus Alert Rules (alerting-rules.yml)

groups:
  - name: anti_fraud_alerts
    interval: 30s
    rules:
      # Alerta de pico de avaliações críticas
      - alert: HighCriticalRiskRate
        expr: |
          rate(risk_evaluations_total{level="CRÍTICO"}[5m]) > 0.1
        for: 5m
        labels:
          severity: critical
        annotations:
          summary: "Taxa elevada de perfis CRÍTICO detectados"
          description: "{{ $value }} avaliações críticas por segundo nos últimos 5 minutos"
      
      # Alerta de degradação de performance
      - alert: SlowRiskEvaluation
        expr: |
          histogram_quantile(0.95, risk_evaluation_duration_seconds_bucket) > 2.0
        for: 5m
        labels:
          severity: warning
        annotations:
          summary: "Avaliações de risco lentas"
          description: "P95 de duração: {{ $value }}s (threshold: 2s)"
      
      # Alerta de reason code específico
      - alert: HighAbuseRate
        expr: |
          rate(reason_codes_triggered_total{code=~"ABU_.*"}[10m]) > 0.5
        for: 10m
        labels:
          severity: warning
        annotations:
          summary: "Taxa elevada de códigos de abuso"
          description: "{{ $value }} códigos ABU_* por segundo nos últimos 10 minutos"
      
      # Alerta de distribuição anormal
      - alert: AbnormalRiskDistribution
        expr: |
          sum(risk_level_distribution{level="CRÍTICO"}) / 
          sum(risk_level_distribution) > 0.05
        for: 15m
        labels:
          severity: warning
        annotations:
          summary: "Mais de 5% dos perfis em nível CRÍTICO"
          description: "Verificar possível ataque ou problema sistêmico"
```

---

## 10. Segurança e Anti-Gaming

### 10.1 Prevenção de Gaming

**Técnicas para evitar manipulação do sistema:**

1. **Rate Limiting por Usuário:**
   - Limitar reavaliações: máx 1 por hora
   - Limitar tentativas de verificação: máx 3 por dia
   - Limitar conexões Belvo: máx 5 por semana

```csharp
public class AntiGamingService
{
    public async Task<bool> CanRequestReevaluation(Guid subscriberId)
    {
        var lastEvaluation = await _context.RiskEvaluations
            .Where(e => e.SubscriberId == subscriberId)
            .OrderByDescending(e => e.EvaluatedAt)
            .FirstOrDefaultAsync();
        
        if (lastEvaluation == null) return true;
        
        var hoursSinceLastEval = (DateTime.UtcNow - lastEvaluation.EvaluatedAt).TotalHours;
        return hoursSinceLastEval >= 1;
    }
    
    public async Task<bool> CanConnectBelvo(Guid subscriberId)
    {
        var weeklyConnections = await _context.ProofOfReserves
            .Where(p => p.SubscriberId == subscriberId && 
                        p.VerifiedAt >= DateTime.UtcNow.AddDays(-7))
            .CountAsync();
        
        return weeklyConnections < 5;
    }
}
```

2. **Detecção de Comportamento Suspeito:**
   - Múltiplas contas com mesmo dispositivo
   - Padrões de teste de limites
   - Criação/deleção rápida de claims

```csharp
public async Task<bool> DetectSuspiciousPattern(Guid subscriberId)
{
    // Verifica se há múltiplas identidades no mesmo dispositivo
    var deviceFingerprint = await GetDeviceFingerprint(subscriberId);
    var accountsOnDevice = await _context.Subscribers
        .Where(s => s.DeviceFingerprint == deviceFingerprint)
        .CountAsync();
    
    if (accountsOnDevice > 3)
    {
        await TriggerReasonCode(subscriberId, "COL_001");
        return true;
    }
    
    // Verifica padrão de teste de limites
    var recentCharges = await _context.Charges
        .Where(c => c.SubscriberId == subscriberId &&
                    c.CreatedAt >= DateTime.UtcNow.AddHours(-1))
        .OrderBy(c => c.Amount)
        .ToListAsync();
    
    if (recentCharges.Count >= 5 && IsIncrementalPattern(recentCharges))
    {
        await TriggerReasonCode(subscriberId, "ABU_004");
        return true;
    }
    
    return false;
}

private bool IsIncrementalPattern(List<Charge> charges)
{
    for (int i = 1; i < charges.Count; i++)
    {
        if (charges[i].Amount <= charges[i - 1].Amount)
            return false;
    }
    return true; // Valores sempre crescentes = teste de limite
}
```

3. **Honeypots e Decoys:**
   - Claims fictícios para detectar scraping
   - Delays aleatórios em respostas (dificulta automação)

```csharp
public async Task<RiskProfile> GetRiskProfile(Guid subscriberId)
{
    // Delay aleatório entre 100-500ms para dificultar timing attacks
    await Task.Delay(Random.Shared.Next(100, 500));
    
    var profile = await _context.RiskProfiles
        .FirstOrDefaultAsync(r => r.SubscriberId == subscriberId && !r.IsExpired);
    
    return profile;
}
```

### 10.2 Proteção de Dados Sensíveis

1. **Criptografia de Reason Codes em Repouso:**

```csharp
public class EncryptedReasonCodes
{
    private readonly IDataProtector _protector;
    
    public EncryptedReasonCodes(IDataProtectionProvider provider)
    {
        _protector = provider.CreateProtector("AntiFraud.ReasonCodes");
    }
    
    public string Encrypt(List<string> codes)
    {
        var json = JsonSerializer.Serialize(codes);
        return _protector.Protect(json);
    }
    
    public List<string> Decrypt(string encrypted)
    {
        var json = _protector.Unprotect(encrypted);
        return JsonSerializer.Deserialize<List<string>>(json) ?? new();
    }
}
```

2. **Audit Logging Imutável:**

```csharp
public class ImmutableAuditLog
{
    public async Task LogRiskEvaluation(RiskEvaluation evaluation)
    {
        // Calcula hash da avaliação
        var hash = ComputeHash(evaluation);
        evaluation.AuditHash = hash;
        
        // Log anterior (chain)
        var previousLog = await _context.RiskEvaluations
            .OrderByDescending(e => e.EvaluatedAt)
            .FirstOrDefaultAsync();
        
        if (previousLog != null)
        {
            evaluation.PreviousHash = previousLog.AuditHash;
        }
        
        await _context.RiskEvaluations.AddAsync(evaluation);
        await _context.SaveChangesAsync();
    }
    
    private string ComputeHash(RiskEvaluation evaluation)
    {
        using var sha256 = SHA256.Create();
        var data = $"{evaluation.SubscriberId}|{evaluation.EvaluatedAt}|" +
                   $"{evaluation.ResultLevel}|{evaluation.ReasonCodes}|" +
                   $"{evaluation.PreviousHash}";
        var bytes = Encoding.UTF8.GetBytes(data);
        var hash = sha256.ComputeHash(bytes);
        return Convert.ToBase64String(hash);
    }
}
```

3. **Segregação de Dados:**
   - Reason codes e sinais financeiros abstratos nunca na mesma tabela que dados PII
   - Acesso restrito via IAM por serviço

### 10.3 Compliance e LGPD

1. **Direito ao Esquecimento:**

```csharp
public async Task DeleteSubscriberData(Guid subscriberId)
{
    // Remove dados pessoais, mas mantém dados estatísticos anonimizados
    var subscriber = await _context.Subscribers.FindAsync(subscriberId);
    
    // Anonimiza em vez de deletar (mantém auditoria)
    subscriber.Name = "DELETED_USER";
    subscriber.Email = $"deleted_{subscriberId}@deleted.local";
    subscriber.CpfCnpj = "***********";
    subscriber.MobilePhone = "***********";
    
    // Marca perfil de risco como anonimizado
    var profiles = await _context.RiskProfiles
        .Where(r => r.SubscriberId == subscriberId)
        .ToListAsync();
    
    foreach (var profile in profiles)
    {
        profile.IsAnonymized = true;
    }
    
    await _context.SaveChangesAsync();
}
```

2. **Transparência Algorítmica:**
   - Documentação pública de como funciona (sem expor regras exatas)
   - Usuário pode solicitar explicação sobre seu perfil

```csharp
public class TransparencyService
{
    public async Task<string> ExplainRiskProfile(Guid subscriberId)
    {
        var profile = await GetCurrentProfile(subscriberId);
        
        return profile.Level switch
        {
            RiskLevel.BAIXO => 
                "Seu perfil foi avaliado como consistente. Não há restrições ativas.",
            
            RiskLevel.MÉDIO => 
                "Detectamos pequenas inconsistências entre seu perfil declarado e " +
                "sinais observáveis. Conecte sua conta bancária para resolver.",
            
            RiskLevel.ALTO => 
                "Detectamos inconsistências relevantes que requerem verificação adicional. " +
                "Ative 2FA e conecte sua conta bancária para remover restrições.",
            
            RiskLevel.CRÍTICO => 
                "Seu perfil requer revisão manual devido a inconsistências graves. " +
                "Entre em contato com o suporte para mais informações.",
            
            _ => "Status indisponível."
        };
    }
}
```

3. **Retenção de Dados:**
   - Risk Profiles: 2 anos após expiração
   - Risk Evaluations (audit): 5 anos
   - Signals: conforme expiração definida (30-90 dias)

```csharp
public class DataRetentionService
{
    public async Task CleanupExpiredData()
    {
        var now = DateTime.UtcNow;
        
        // Remove Risk Profiles antigos (2 anos)
        var oldProfiles = await _context.RiskProfiles
            .Where(r => r.ExpiresAt < now.AddYears(-2))
            .ToListAsync();
        _context.RiskProfiles.RemoveRange(oldProfiles);
        
        // Remove Signals expirados
        var expiredSignals = await _context.Signals
            .Where(s => s.ExpiresAt < now)
            .ToListAsync();
        _context.Signals.RemoveRange(expiredSignals);
        
        // Remove Claims invalidados antigos (1 ano)
        var oldClaims = await _context.Claims
            .Where(c => c.Status == ClaimStatus.Invalidated &&
                        c.DeclaredAt < now.AddYears(-1))
            .ToListAsync();
        _context.Claims.RemoveRange(oldClaims);
        
        await _context.SaveChangesAsync();
    }
}
```

---

## Resumo Executivo

### Componentes Implementados

1. **Módulo de Anti-Fraude Social** com limites éticos claros
2. **Objetos**: Claims, Signals, RiskProfile com ciclo de vida completo
3. **Taxonomia**: 15 reason_codes categorizados (ECO, ABU, COL)
4. **Policy Engine**: versionado, determinístico, com controles progressivos
5. **Lifecycle**: expiração, reavaliação, histerese, cooldown
6. **Integrações**: Membership, Score Privado, Proof of Reserve (Belvo)
7. **APIs**: contratos mínimos (membro + admin) com exibição semântica
8. **Modelo de Dados**: entidades completas com auditoria
9. **Observabilidade**: métricas, logs, traces, alertas
10. **Segurança**: anti-gaming, criptografia, LGPD

### Princípios Garantidos

✅ Não acusa crime nem rotula como fraudador  
✅ Não expõe dados financeiros ou reason_codes ao usuário  
✅ Classificações semânticas (BAIXO/MÉDIO/ALTO/CRÍTICO) com expiração  
✅ Controles reversíveis, auditáveis, determinísticos e versionados  
✅ Risco expira e pode reduzir com consistência (sem pena eterna)  

### Próximos Passos de Implementação

1. Criar entidades no Entity Framework Core
2. Implementar migrações do banco de dados
3. Implementar serviços (PolicyEngine, RiskLifecycle, etc.)
4. Criar endpoints de API (membro + admin)
5. Adicionar métricas e observabilidade
6. Implementar testes unitários e de integração
7. Documentar APIs com Swagger/OpenAPI
8. Integrar com Belvo para Proof of Reserve
9. Configurar alertas no Prometheus
10. Validar compliance LGPD

### Tecnologias Utilizadas

- **ASP.NET Core 10.0**: BFF e Policy Engine
- **Entity Framework Core 9.0**: Persistência
- **OpenTelemetry**: Observabilidade
- **Prometheus**: Métricas
- **Jaeger**: Distributed Tracing
- **Keycloak**: Autenticação
- **Belvo**: Open Finance (sinais abstratos)
- **SQL Server 2022**: Banco de dados

---

**Documento versionado**: v1.0  
**Data**: 2026-02-08  
**Status**: Especificação completa para implementação
