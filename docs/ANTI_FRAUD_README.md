# Anti-Fraude Social - Guia de Implementação

## Visão Geral

O módulo de Anti-Fraude Social detecta inconsistências entre narrativas declaradas e sinais observáveis, gerando perfis de risco semânticos (BAIXO/MÉDIO/ALTO/CRÍTICO) para orientar controles progressivos reversíveis.

### Princípios Fundamentais

✅ **Não acusa crime** nem rotula usuário como fraudador  
✅ **Não expõe dados sensíveis** (renda, extratos, reason_codes)  
✅ **Classificações semânticas** com expiração e reavaliação  
✅ **Controles reversíveis** e auditáveis  
✅ **Risco expira** - sem "pena eterna"  

## Arquitetura

```
┌────────────────────────────────────────────────────────────┐
│                    FastPix BFF API                          │
├────────────────────────────────────────────────────────────┤
│                                                             │
│  ┌──────────────┐    ┌─────────────┐    ┌──────────────┐  │
│  │ RiskService  │───▶│ PolicyEngine│───▶│ ReasonCodes  │  │
│  │(Orchestrator)│    │  (Rules)    │    │  (Taxonomy)  │  │
│  └──────┬───────┘    └─────────────┘    └──────────────┘  │
│         │                                                   │
│         ▼                                                   │
│  ┌─────────────────────────────────────────────────────┐  │
│  │           Database (SQL Server)                      │  │
│  │  - RiskProfiles      - Claims                        │  │
│  │  - RiskEvaluations   - Signals                       │  │
│  │  - ActiveControls    - ProofOfReserve               │  │
│  └─────────────────────────────────────────────────────┘  │
│                                                             │
└────────────────────────────────────────────────────────────┘
         │                      │
         ▼                      ▼
    ┌─────────┐          ┌──────────┐
    │  Belvo  │          │  Keycloak│
    │ (Open   │          │  (Auth)  │
    │ Finance)│          └──────────┘
    └─────────┘
```

## Componentes Principais

### 1. Entities (Entidades)

#### RiskProfile
Perfil de risco atual com classificação semântica.

```csharp
public class RiskProfile
{
    public Guid Id { get; set; }
    public Guid SubscriberId { get; set; }
    public RiskLevel Level { get; set; } // BAIXO/MÉDIO/ALTO/CRÍTICO
    public DateTime EvaluatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public string ActiveControlsJson { get; set; }
    public string ReasonCodesInternal { get; set; } // Nunca exposto
    // ...
}
```

#### Claim
Declarações do usuário (renda estimada, intenção de compra, etc).

```csharp
public class Claim
{
    public Guid Id { get; set; }
    public ClaimType Type { get; set; }
    public string ValueJson { get; set; }
    public ClaimStatus Status { get; set; } // Declared/Verified/Invalidated
    // ...
}
```

#### Signal
Sinais observáveis **abstratos** (não expõe dados brutos).

```csharp
public class Signal
{
    public Guid Id { get; set; }
    public SignalType Type { get; set; }
    public string AbstractValue { get; set; } // Ex: "MEDIUM", "STABLE"
    public DateTime ExpiresAt { get; set; }
    // ...
}
```

### 2. Services

#### RiskPolicyEngine
Motor de avaliação de risco. Implementa lógica determinística e versionada.

**Responsabilidades:**
- Avaliar claims e signals
- Disparar reason codes
- Calcular nível de risco
- Aplicar histerese
- Determinar controles progressivos

```csharp
var output = await _policyEngine.EvaluateAsync(input, ct);
// output.RiskProfile.Level => RiskLevel.MÉDIO
// output.TriggeredReasonCodes => ["ECO_001", "ABU_001"]
// output.AppliedControls => [RequireEmailVerification, LimitChargeFrequency]
```

#### RiskService
Serviço de orquestração. Gerencia ciclo de vida completo.

**Responsabilidades:**
- Disparar avaliações/reavaliações
- Verificar capacidade (Belvo)
- Declarar claims
- Aplicar controles
- Gerenciar cooldowns
- Auditoria imutável

```csharp
// Trigger evaluation
var profile = await _riskService.TriggerReevaluationAsync(
    subscriberId, "charge_creation", ct);

// Verify capacity via Belvo
var result = await _riskService.VerifyCapacityAsync(
    subscriberId, belvoLinkId, ct);
```

### 3. Reason Codes (Internos)

**Taxonomia:**

| Category | Code | Description | Severity |
|----------|------|-------------|----------|
| **Economic** | ECO_001 | Renda inconsistente com saldo | Média |
| | ECO_002 | Cobrança desproporcional | **Alta** |
| | ECO_005 | Crédito extremo vs capacidade | **Alta** |
| **Abuse** | ABU_001 | Velocidade de cobranças suspeita | Média |
| | ABU_002 | Taxa de reembolso alta | **Alta** |
| | ABU_003 | Múltiplas disputas | **CRÍTICA** |
| **Collision** | COL_001 | Múltiplas identidades/dispositivo | **Alta** |
| | COL_002 | IP com risco elevado | Média |

**Mapeamento → Risk Level:**
- 1+ Crítico = CRÍTICO
- 2+ Alto ou (1 Alto + 2 Médio) = ALTO
- 3+ Médio ou 1 Alto = MÉDIO
- Outros = BAIXO

### 4. Controles Progressivos (Step-Up/Down)

| Risk Level | Controles Aplicados |
|------------|---------------------|
| **BAIXO** | Nenhum |
| **MÉDIO** | ✓ Email verification<br>✓ Limit 10 charges/day |
| **ALTO** | ✓ Require 2FA<br>✓ Max amount R$ 500<br>✓ Max 5 charges/day |
| **CRÍTICO** | ✓ Manual review required<br>✓ Max amount R$ 100<br>✓ Max 1 charge/day + 24h cooldown<br>✓ Proof of Reserve required |

## APIs

### Member-Facing (User)

#### `GET /api/risk/my-profile`
Obtém perfil de risco do usuário. **Sem reason codes**.

**Response:**
```json
{
  "riskLevel": "MÉDIO",
  "description": "Seu perfil está em revisão...",
  "evaluatedAt": "2026-02-08T20:00:00Z",
  "nextReviewAt": "2026-03-10T20:00:00Z",
  "activeControls": [
    {
      "type": "RequireEmailVerification",
      "description": "Verifique seu e-mail para continuar"
    }
  ],
  "recommendedActions": [
    "Complete seu perfil",
    "Conecte sua conta bancária (Open Finance)"
  ]
}
```

#### `POST /api/risk/verify-capacity`
Verifica capacidade financeira via Belvo.

**Request:**
```json
{
  "belvoLinkId": "link-uuid-from-belvo"
}
```

**Response:**
```json
{
  "verified": true,
  "message": "Capacidade financeira verificada com sucesso",
  "newRiskLevel": "BAIXO",
  "validUntil": "2026-05-08T20:00:00Z"
}
```

### Admin-Facing (Internal)

#### `GET /api/admin/risk/profile/{subscriberId}`
Obtém perfil completo **com reason codes** (auditoria).

**Response:**
```json
{
  "subscriberId": "uuid",
  "riskLevel": "ALTO",
  "confidenceScore": 0.85,
  "reasonCodes": ["ECO_002", "ABU_001", "COL_002"],
  "activeControls": [...],
  "evaluationTrace": {
    "claimsEvaluated": 3,
    "signalsEvaluated": 5,
    "triggeredRules": ["ECO_002: Amount 5000 > capacity Medium"]
  }
}
```

#### `POST /api/admin/risk/reevaluate/{subscriberId}`
Força reavaliação manual.

**Request:**
```json
{
  "reason": "manual_review_after_support_contact"
}
```

## Integração

### 1. Registrar Services (Program.cs)

```csharp
// Anti-Fraud Services
builder.Services.AddScoped<RiskPolicyEngine>();
builder.Services.AddScoped<RiskService>();

// Register endpoints
app.MapAntiFraudEndpoints();
```

### 2. Integrar com Criação de Cobranças

```csharp
app.MapPost("/api/charges/pix", async (
    PixChargeRequest request,
    ChargeService chargeService,
    RiskService riskService,
    CancellationToken ct) =>
{
    // 1. Verificar perfil de risco
    var profile = await riskService.GetCurrentProfileAsync(subscriberId, ct);
    
    if (profile != null && profile.RiskLevel == "CRÍTICO")
    {
        return Results.Problem(
            detail: "Seu perfil requer revisão manual. Entre em contato com o suporte.",
            statusCode: 403
        );
    }
    
    // 2. Verificar limites (se ALTO)
    if (profile?.RiskLevel == "ALTO")
    {
        var controls = profile.ActiveControls;
        var limitControl = controls.FirstOrDefault(c => c.Type == "LimitChargeAmount");
        
        if (limitControl != null)
        {
            var maxAmount = 500m; // Extrair do control.Parameters
            if (request.Amount > maxAmount)
            {
                return Results.Problem(
                    detail: $"Valor máximo permitido: R$ {maxAmount}",
                    statusCode: 403
                );
            }
        }
    }
    
    // 3. Criar cobrança normalmente
    var charge = await chargeService.CreatePixChargeAsync(request, ct);
    
    // 4. Disparar reavaliação assíncrona
    _ = Task.Run(async () => 
        await riskService.TriggerReevaluationAsync(
            subscriberId, "charge_creation", ct), ct);
    
    return Results.Created($"/api/charges/{charge.Id}", charge);
});
```

### 3. Integrar com Open Finance (Belvo)

```csharp
// Usuário conecta conta Belvo
var belvoLinkId = await BelvoService.CreateLink(subscriberId);

// Após conexão bem-sucedida, verifica capacidade
var result = await riskService.VerifyCapacityAsync(
    subscriberId, 
    belvoLinkId, 
    ct);

// result.NewRiskLevel => "BAIXO" (se capacidade verificada)
```

## Ciclo de Vida do Risco

### Expiração

Todo RiskProfile expira após um período:
- BAIXO: 90 dias
- MÉDIO: 30 dias
- ALTO: 15 dias
- CRÍTICO: 7 dias

Após expiração, reavaliação automática é disparada.

### Reavaliação

**Triggers:**
1. Expiração natural
2. Novo Signal capturado
3. Novo Claim declarado
4. Evento significativo (disputa, refund)
5. Solicitação manual (admin)

### Histerese

Previne oscilações rápidas:
- Min 7 dias entre mudanças de nível
- Uplift requer 80% confiança
- Downgrade permite 40% confiança

### Cooldown

Throttling de ações sensíveis:
- Reavaliação manual: 1 por hora
- Conexão Belvo: 5 por semana
- Após bloqueio: 24h cooldown

## Observabilidade

### Métricas (Prometheus)

```
# Total de avaliações
risk_evaluations_total{level="MÉDIO"}

# Duração de avaliações
risk_evaluation_duration_seconds

# Distribuição atual
risk_level_distribution{level="ALTO"}

# Controles aplicados
progressive_controls_applied_total{type="Require2FA"}

# Reason codes disparados
reason_codes_triggered_total{code="ECO_002"}
```

### Logs Estruturados

```csharp
_logger.LogInformation(
    "Risk evaluation completed for {SubscriberId}: " +
    "Level={Level}, ReasonCodes={ReasonCodes}, Duration={Duration}ms",
    subscriberId, level, codes, duration);
```

### Distributed Tracing

```
Span: EvaluateRisk
  ├─ Span: CollectClaims (count=3)
  ├─ Span: CollectSignals (count=5)
  └─ Span: EvaluateReasonCodes (codes_triggered=2)
```

## Segurança & Compliance

### LGPD

✅ **Direito ao Esquecimento**: anonimização mantendo auditoria  
✅ **Minimização de Dados**: apenas sinais abstratos  
✅ **Transparência**: usuário pode solicitar explicação  
✅ **Retenção**: RiskProfiles (2 anos), Evaluations (5 anos)  

### Anti-Gaming

✅ **Rate Limiting**: por usuário e ação  
✅ **Cooldowns**: throttling de ações sensíveis  
✅ **Detecção de Padrões**: teste de limites, múltiplas identidades  
✅ **Audit Hash Chain**: blockchain-like para imutabilidade  

### Criptografia

```csharp
// Reason codes criptografados em repouso
var encrypted = _protector.Protect(JsonSerializer.Serialize(codes));
profile.ReasonCodesInternal = encrypted;
```

## Roadmap

### Fase 1 (Atual)
- [x] Entidades e modelo de dados
- [x] Policy Engine com reason codes
- [x] RiskService (orquestração)
- [x] APIs (member + admin)
- [x] Migração de banco de dados

### Fase 2 (Próximos Passos)
- [ ] Integração completa com Belvo (sinais reais)
- [ ] Background jobs (expiration checker)
- [ ] Dashboard admin (estatísticas, alertas)
- [ ] Métricas Prometheus completas
- [ ] Testes unitários e de integração

### Fase 3 (Futuro)
- [ ] Machine Learning para detecção de anomalias
- [ ] Análise comportamental (typing patterns)
- [ ] Device fingerprinting avançado
- [ ] Integração com serviços de IP intelligence
- [ ] Score privado dinâmico

## Exemplos de Uso

### Exemplo 1: Usuário Novo (BAIXO)

```csharp
// 1. Usuário se cadastra
var subscriber = CreateSubscriber(...);

// 2. Primeira avaliação (sem sinais)
var profile = await riskService.TriggerReevaluationAsync(
    subscriber.Id, "user_registration", ct);
// profile.Level => RiskLevel.BAIXO (default)

// 3. Usuário cria cobranças normalmente
// Sem restrições
```

### Exemplo 2: Inconsistência Detectada (MÉDIO → ALTO)

```csharp
// 1. Usuário declara renda
await riskService.DeclareClaimAsync(
    subscriberId, 
    ClaimType.EstimatedMonthlyIncome,
    new Dictionary<string, object> { { "range", "5k-20k" } },
    ct);

// 2. Usuário tenta cobrança de R$ 10.000
// Sistema detecta inconsistência (ECO_002)
var profile = await riskService.GetCurrentProfileAsync(subscriberId, ct);
// profile.Level => "ALTO"
// profile.ActiveControls => [Require2FA, LimitChargeAmount]

// 3. Usuário conecta conta Belvo e verifica capacidade
var result = await riskService.VerifyCapacityAsync(
    subscriberId, belvoLinkId, ct);
// result.NewRiskLevel => "MÉDIO" (melhora)
```

### Exemplo 3: Admin Investigando

```csharp
// 1. Admin vê alerta de perfil CRÍTICO
var profile = await riskService.GetAdminProfileAsync(subscriberId, ct);
// profile.ReasonCodes => ["ABU_003", "COL_001"]

// 2. Admin visualiza histórico
var history = await riskService.GetEvaluationHistoryAsync(subscriberId);
// Vê evolução: BAIXO → MÉDIO → ALTO → CRÍTICO

// 3. Admin força reavaliação após contato com usuário
var result = await riskService.TriggerReevaluationAsync(
    subscriberId, "manual_review_cleared", ct);
// result.Level => RiskLevel.MÉDIO (downgrade)
```

## Suporte

Para dúvidas ou problemas:

1. Consulte a [especificação completa](./ANTI_FRAUD_SOCIAL_SPEC.md)
2. Verifique logs estruturados no Jaeger/Prometheus
3. Entre em contato com a equipe de segurança

---

**Versão**: 1.0  
**Última atualização**: 2026-02-08  
**Autores**: FastPix Engineering Team
