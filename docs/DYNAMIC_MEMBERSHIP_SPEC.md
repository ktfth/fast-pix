# Especificação de Sistema de Membership Dinâmico

## 1. Conceito de Membership

### 1.1 Definições

- **Plan (Plano)**: Aspecto comercial e contratual. Define o produto que o membro assinou (ex: Plan Free, Plan Premium). É escolhido pelo usuário no momento da adesão. Determina o valor de recorrência.

- **Tier (Camada)**: Aspecto operacional e dinâmico. Define o nível de acesso e benefícios EFETIVOS do membro em um dado momento. É calculado automaticamente pelo Policy Engine com base em score contextual, comportamento de pagamento e outros sinais. NÃO é escolhido pelo usuário.

- **Status**: Estado operacional do membership em relação à cobrança e acesso.

- **Entitlements**: Conjunto explícito de permissões, limites e benefícios concedidos ao membro. São determinados pelo Tier atual e consumidos por frontend/gateway/API.

### 1.2 Estados do Membership

| Status | Descrição | Acesso | Cobrança |
|--------|-----------|--------|----------|
| `Active` | Membership ativo, pagamento em dia | Completo conforme Tier | Normal |
| `Grace` | Pagamento atrasado há menos de 7 dias | Reduzido (degradação suave) | Pendente |
| `Paused` | Membership pausado pelo usuário | Somente-leitura básico | Suspensa |
| `Suspended` | Inadimplência prolongada (>7 dias) | Bloqueado | Bloqueada |
| `Cancelled` | Membership cancelado | Nenhum | Finalizada |

### 1.3 Relação entre Plan, Tier e Status

```
Member {
  Plan: "Premium"           // Aspecto comercial (escolhido)
  Tier: "B"                 // Aspecto operacional (calculado)
  Status: "Active"          // Estado operacional (evento-driven)
  Entitlements: [...]       // Resultado final (consumível)
}
```

**Exemplo de fluxo:**
1. Usuário assina Plan Premium (R$ 99/mês)
2. Policy Engine avalia score contextual e define Tier = A (acesso máximo)
3. Status = Active (pagamento em dia)
4. Entitlements = todas features Premium + limites elevados do Tier A
5. Usuário atrasa pagamento → Status = Grace → Entitlements reduzidos temporariamente
6. Score contextual piora → Tier = B → Entitlements ajustados (limites reduzidos)

## 2. Modelo de Tiers

### 2.1 Tiers Propostos

| Tier | Nome Semântico | Score Contextual | Confidence | Descrição |
|------|----------------|------------------|------------|-----------|
| `A` | Confiável | ≥ 75 | ≥ 0.8 | Membro com histórico positivo, score elevado, baixo risco |
| `B` | Padrão | 50-74 | ≥ 0.7 | Membro com histórico neutro, score médio, risco moderado |
| `C` | Restrito | < 50 | ≥ 0.6 | Membro com histórico negativo, score baixo, risco elevado |
| `Pending` | Avaliação | N/A | < 0.6 | Score não disponível ou confiança insuficiente |

**Nota**: Os valores numéricos de score NÃO são expostos ao usuário. Apenas classificações semânticas.

### 2.2 Entitlements por Tier

```json
{
  "A": {
    "transactionLimits": {
      "dailyMaxAmount": 50000.00,
      "monthlyMaxAmount": 500000.00,
      "dailyMaxCount": 100,
      "maxSingleTransaction": 10000.00
    },
    "features": {
      "instantPix": true,
      "scheduledPix": true,
      "recurringPix": true,
      "qrCodeBatch": true,
      "webhookPriority": "high",
      "apiRateLimit": 1000,
      "openFinanceAutoRefresh": true
    },
    "support": {
      "priority": "high",
      "sla": "2h"
    }
  },
  "B": {
    "transactionLimits": {
      "dailyMaxAmount": 20000.00,
      "monthlyMaxAmount": 200000.00,
      "dailyMaxCount": 50,
      "maxSingleTransaction": 5000.00
    },
    "features": {
      "instantPix": true,
      "scheduledPix": true,
      "recurringPix": false,
      "qrCodeBatch": false,
      "webhookPriority": "normal",
      "apiRateLimit": 500,
      "openFinanceAutoRefresh": false
    },
    "support": {
      "priority": "normal",
      "sla": "24h"
    }
  },
  "C": {
    "transactionLimits": {
      "dailyMaxAmount": 5000.00,
      "monthlyMaxAmount": 50000.00,
      "dailyMaxCount": 20,
      "maxSingleTransaction": 1000.00
    },
    "features": {
      "instantPix": true,
      "scheduledPix": false,
      "recurringPix": false,
      "qrCodeBatch": false,
      "webhookPriority": "low",
      "apiRateLimit": 100,
      "openFinanceAutoRefresh": false
    },
    "support": {
      "priority": "low",
      "sla": "48h"
    }
  },
  "Pending": {
    "transactionLimits": {
      "dailyMaxAmount": 1000.00,
      "monthlyMaxAmount": 10000.00,
      "dailyMaxCount": 5,
      "maxSingleTransaction": 500.00
    },
    "features": {
      "instantPix": true,
      "scheduledPix": false,
      "recurringPix": false,
      "qrCodeBatch": false,
      "webhookPriority": "low",
      "apiRateLimit": 50,
      "openFinanceAutoRefresh": false
    },
    "support": {
      "priority": "low",
      "sla": "72h"
    }
  }
}
```

### 2.3 Consumo de Entitlements

**Gateway (Kong/API Gateway):**
- Consulta entitlements via header `X-Member-Id`
- Aplica `apiRateLimit` dinamicamente
- Valida `transactionLimits` antes de processar

**Frontend:**
- Consulta endpoint `GET /api/membership/current`
- Habilita/desabilita features conforme `features`
- Exibe limites de forma semântica (ex: "Você está no nível Padrão com limite de 50 transações/dia")

**Backend:**
- Valida limites antes de criar cobranças
- Aplica webhookPriority na fila de processamento
- Registra tentativas de violação para ajuste de score

## 3. Policy Engine (Motor de Decisão)

### 3.1 Inputs

```typescript
interface PolicyEngineInput {
  memberId: string;
  currentTier: Tier | null;
  scoreContextual: {
    value: number;           // 0-100 (privado, não exposto)
    confidence: number;      // 0-1 (confiança do score)
    calculatedAt: Date;
    expiresAt: Date;
    source: "belvo" | "internal" | "unknown";
  } | null;
  paymentState: {
    status: "current" | "grace" | "overdue" | "suspended";
    lastPaidAt: Date | null;
    overdueCount: number;
    consecutivePayments: number;
  };
  behaviorSignals: {
    suspiciousActivityCount: number;
    failedAuthCount: number;
    rateLimitViolations: number;
    chargebackCount: number;
  };
  membershipAge: number;      // Dias desde criação
  lastTierChange: Date | null;
}
```

### 3.2 Output

```typescript
interface PolicyDecision {
  memberId: string;
  decidedAt: Date;
  tier: Tier;
  entitlements: Entitlements;
  validUntil: Date;          // Validade da decisão
  nextReviewAt: Date;        // Próxima avaliação automática
  reason: string;            // Justificativa legível (auditoria)
  actions: PolicyAction[];   // Ações recomendadas
  policyVersion: string;     // Versão da política aplicada
}

interface PolicyAction {
  type: "notify" | "restrict" | "upgrade" | "review" | "revalidate_score";
  target: string;
  params: Record<string, any>;
}
```

### 3.3 Versionamento de Políticas

Cada política é versionada semanticamente (ex: `v1.2.0`) e registrada no banco de dados:

```typescript
interface PolicyVersion {
  version: string;
  activatedAt: Date;
  deactivatedAt: Date | null;
  rules: PolicyRuleSet;
  changelog: string;
}
```

Permite:
- Auditoria de decisões passadas
- Rollback de políticas
- A/B testing de regras
- Análise de impacto de mudanças

### 3.4 Algoritmo Simplificado

```typescript
function decideTier(input: PolicyEngineInput): PolicyDecision {
  // 1. Avaliação de inadimplência (prioridade máxima)
  if (input.paymentState.status === "suspended") {
    return {
      tier: "C",
      reason: "Inadimplência prolongada",
      actions: [{ type: "restrict", target: "payment_required" }],
      validUntil: addDays(now(), 1),
      nextReviewAt: addDays(now(), 1)
    };
  }

  // 2. Avaliação de score contextual
  const score = input.scoreContextual;
  if (!score || score.confidence < 0.6 || isExpired(score.expiresAt)) {
    return {
      tier: "Pending",
      reason: "Score não disponível ou expirado",
      actions: [{ type: "revalidate_score", target: "open_finance" }],
      validUntil: addDays(now(), 7),
      nextReviewAt: addDays(now(), 3)
    };
  }

  // 3. Avaliação de sinais de abuso
  if (input.behaviorSignals.suspiciousActivityCount > 5) {
    return {
      tier: "C",
      reason: "Atividade suspeita detectada",
      actions: [{ type: "review", target: "fraud_team" }],
      validUntil: addDays(now(), 7),
      nextReviewAt: addDays(now(), 7)
    };
  }

  // 4. Decisão baseada em score com histerese
  const currentTier = input.currentTier;
  const newTier = calculateTierWithHysteresis(score.value, currentTier);

  return {
    tier: newTier,
    reason: `Score ${getSemanticScore(score.value)}, confiança ${(score.confidence * 100).toFixed(0)}%`,
    actions: generateActions(newTier, currentTier),
    validUntil: score.expiresAt,
    nextReviewAt: calculateNextReview(score.expiresAt, input.membershipAge)
  };
}
```

## 4. Regras de Transição

### 4.1 Avaliação Periódica

- **Automática**: A cada 7 dias ou quando score expira
- **Trigger por evento**: Pagamento recebido, pagamento atrasado, score atualizado
- **Sob demanda**: Membro solicita reavaliação (limitado a 1x/semana)

### 4.2 Histerese (Anti-Flapping)

Para evitar oscilações frequentes de Tier, aplicamos histerese:

```
Upgrade (B → A): Score ≥ 78 (3 pontos acima do limiar)
Downgrade (A → B): Score < 72 (3 pontos abaixo do limiar)
```

**Exemplo:**
- Tier atual: B (score 70)
- Score sobe para 76 → Mantém B (não atingiu 78)
- Score sobe para 79 → Upgrade para A
- Score cai para 74 → Mantém A (não caiu abaixo de 72)
- Score cai para 70 → Downgrade para B

### 4.3 Grace Period

**Para downgrades:**
- Tier A → B: Grace period de 14 dias (mantém entitlements de A)
- Tier B → C: Grace period de 7 dias (mantém entitlements de B)

**Para inadimplência:**
- 0-7 dias: Status = Grace, mantém acesso com aviso
- 7-30 dias: Status = Suspended, Tier = C, acesso bloqueado
- >30 dias: Status = Cancelled, membership encerrado

### 4.4 Cooldown de Mudanças

Para evitar gaming do sistema:
- Mínimo 14 dias entre downgrades (exceto inadimplência)
- Mínimo 30 dias entre upgrades manuais via override

## 5. Integração com Cobrança

### 5.1 Eventos do Asaas

```typescript
interface AsaasWebhookEvent {
  event: "PAYMENT_RECEIVED" | "PAYMENT_OVERDUE" | "PAYMENT_DELETED";
  payment: {
    id: string;
    status: string;
    value: number;
    dueDate: Date;
  };
}
```

### 5.2 Mapeamento de Eventos

| Evento Asaas | Ação no Membership |
|--------------|-------------------|
| `PAYMENT_RECEIVED` | Status → Active, incrementa `consecutivePayments`, agenda próxima avaliação |
| `PAYMENT_OVERDUE` (< 7 dias) | Status → Grace, mantém Tier, envia notificação |
| `PAYMENT_OVERDUE` (≥ 7 dias) | Status → Suspended, Tier → C, bloqueia acesso |
| `PAYMENT_DELETED` | Status → Cancelled, remove entitlements |

### 5.3 Separação Status Financeiro vs Tier

```
Status Financeiro (Asaas)  ≠  Tier (Score)
     ↓                              ↓
  Bloqueio                    Limites/Features
```

**Cenários:**
1. **Status = Active, Tier = A**: Acesso completo, limites máximos
2. **Status = Active, Tier = C**: Acesso liberado, mas limites reduzidos
3. **Status = Grace, Tier = A**: Acesso temporário, limites mantidos com aviso
4. **Status = Suspended, Tier = A**: Acesso bloqueado, independente do Tier

### 5.4 Comportamento em Inadimplência

**Temporária (< 7 dias):**
- Mantém Tier atual
- Reduz entitlements em 50% (soft limit)
- Exibe banner de pagamento pendente
- Não afeta score contextual

**Prolongada (≥ 7 dias):**
- Força Tier = C
- Bloqueia criação de novas cobranças
- Permite apenas consulta de cobranças existentes
- Registra evento negativo no histórico (pode afetar futuras avaliações)

## 6. Integração com Score Privado

### 6.1 Revalidação Automática

```typescript
interface ScoreRevalidationPolicy {
  triggers: {
    scheduled: {
      frequency: "7_days" | "14_days" | "30_days";
      dependsOnTier: true;
    };
    eventBased: {
      afterPayment: true;
      afterLargeTransaction: true;    // > R$ 5.000
      afterScoreExpiry: true;
    };
  };
  gracePeriod: {
    ifFailed: "7_days";              // Mantém Tier por 7 dias se revalidação falhar
    maxRetries: 3;
  };
}
```

**Frequência por Tier:**
- Tier A: Revalidação a cada 30 dias
- Tier B: Revalidação a cada 14 dias
- Tier C: Revalidação a cada 7 dias
- Pending: Revalidação sob demanda

### 6.2 Tratamento de Falhas de Open Finance

**Estratégia defensiva:**

1. **Falha temporária** (timeout, 5xx):
   - Mantém Tier atual
   - Agenda retry em 4h, 8h, 24h
   - Marca score como "stale" após 3 falhas

2. **Falha de autenticação** (401, 403):
   - Notifica membro para reautorizar consentimento
   - Mantém Tier por 7 dias (grace)
   - Após 7 dias → Tier = Pending

3. **Sem dados** (link inválido, conta fechada):
   - Tier = Pending imediatamente
   - Solicita novo link Open Finance

4. **Score expirado** (> 30 dias):
   - Marca como "stale"
   - Inicia revalidação automática
   - Mantém Tier por 7 dias (grace)

### 6.3 Uso de Confidence e Validade

```typescript
interface ScoreEvaluation {
  useScore(score: ContextualScore): boolean {
    if (score.confidence < 0.6) return false;
    if (isExpired(score.expiresAt)) return false;
    if (score.source === "unknown") return false;
    return true;
  }

  adjustTierBasedOnConfidence(baseTier: Tier, confidence: number): Tier {
    if (confidence < 0.7) return downgradeTier(baseTier);
    return baseTier;
  }
}
```

**Validade do Score:**
- Belvo: 30 dias (padrão Open Finance)
- Internal: 15 dias (baseado em comportamento)
- Após expiração: Grace period de 7 dias antes de downgrade

## 7. Modelo de Dados

### 7.1 Entidades Principais

```csharp
/// <summary>
/// Membership principal do membro.
/// </summary>
public class Membership
{
    public Guid Id { get; set; }
    public Guid SubscriberId { get; set; }
    
    // Aspecto comercial
    public string Plan { get; set; }                    // "Free", "Premium", "Enterprise"
    public MembershipStatus Status { get; set; }         // Active, Grace, Paused, Suspended, Cancelled
    
    // Aspecto operacional
    public MembershipTier CurrentTier { get; set; }      // A, B, C, Pending
    public DateTime TierValidUntil { get; set; }
    public DateTime NextReviewAt { get; set; }
    
    // Score contextual
    public decimal? ContextualScore { get; set; }        // 0-100 (privado, não exposto)
    public decimal? ScoreConfidence { get; set; }        // 0-1
    public DateTime? ScoreCalculatedAt { get; set; }
    public DateTime? ScoreExpiresAt { get; set; }
    public string? ScoreSource { get; set; }             // "belvo", "internal"
    
    // Cobrança
    public DateTime? LastPaidAt { get; set; }
    public int OverdueCount { get; set; }
    public int ConsecutivePayments { get; set; }
    
    // Auditoria
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public int MembershipAgeInDays => (DateTime.UtcNow - CreatedAt).Days;
    
    // Navegação
    public Subscriber Subscriber { get; set; } = null!;
    public ICollection<MembershipHistory> History { get; set; } = new List<MembershipHistory>();
    public ICollection<PolicyDecision> Decisions { get; set; } = new List<PolicyDecision>();
}

/// <summary>
/// Histórico de mudanças de Tier e Status.
/// </summary>
public class MembershipHistory
{
    public Guid Id { get; set; }
    public Guid MembershipId { get; set; }
    
    public MembershipTier? FromTier { get; set; }
    public MembershipTier ToTier { get; set; }
    public MembershipStatus? FromStatus { get; set; }
    public MembershipStatus ToStatus { get; set; }
    
    public string Reason { get; set; } = string.Empty;
    public string Source { get; set; } = "SYSTEM";      // SYSTEM, ADMIN, POLICY_ENGINE
    public DateTime ChangedAt { get; set; }
    
    public Membership Membership { get; set; } = null!;
}

/// <summary>
/// Registro de decisão do Policy Engine (auditoria).
/// </summary>
public class PolicyDecision
{
    public Guid Id { get; set; }
    public Guid MembershipId { get; set; }
    
    public string PolicyVersion { get; set; } = "1.0.0";
    public DateTime DecidedAt { get; set; }
    public MembershipTier DecidedTier { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string InputSnapshot { get; set; } = "{}";   // JSON do input
    public string OutputSnapshot { get; set; } = "{}";  // JSON do output
    
    public DateTime ValidUntil { get; set; }
    public DateTime NextReviewAt { get; set; }
    
    public Membership Membership { get; set; } = null!;
}

/// <summary>
/// Override manual de Tier (com expiração).
/// </summary>
public class MembershipOverride
{
    public Guid Id { get; set; }
    public Guid MembershipId { get; set; }
    
    public MembershipTier OverrideTier { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string AdminId { get; set; } = string.Empty;
    
    public DateTime AppliedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public bool IsActive => DateTime.UtcNow < ExpiresAt;
    
    public Membership Membership { get; set; } = null!;
}

public enum MembershipStatus
{
    Active,
    Grace,
    Paused,
    Suspended,
    Cancelled
}

public enum MembershipTier
{
    A,
    B,
    C,
    Pending
}
```

### 7.2 Entitlements (Estrutura JSON)

Armazenado como JSON column ou propriedade calculada:

```csharp
public class Entitlements
{
    public TransactionLimits TransactionLimits { get; set; } = new();
    public Features Features { get; set; } = new();
    public Support Support { get; set; } = new();
}

public class TransactionLimits
{
    public decimal DailyMaxAmount { get; set; }
    public decimal MonthlyMaxAmount { get; set; }
    public int DailyMaxCount { get; set; }
    public decimal MaxSingleTransaction { get; set; }
}

public class Features
{
    public bool InstantPix { get; set; }
    public bool ScheduledPix { get; set; }
    public bool RecurringPix { get; set; }
    public bool QrCodeBatch { get; set; }
    public string WebhookPriority { get; set; } = "normal";
    public int ApiRateLimit { get; set; }
    public bool OpenFinanceAutoRefresh { get; set; }
}

public class Support
{
    public string Priority { get; set; } = "normal";
    public string Sla { get; set; } = "24h";
}
```

## 8. Contratos de API

### 8.1 Consulta de Estado Atual (Membro)

```http
GET /api/membership/current
Authorization: Bearer {token}
```

**Response 200 OK:**
```json
{
  "plan": "Premium",
  "status": "active",
  "tier": {
    "level": "B",
    "name": "Padrão",
    "description": "Acesso padrão com limites moderados"
  },
  "entitlements": {
    "transactionLimits": {
      "dailyMaxAmount": 20000.00,
      "monthlyMaxAmount": 200000.00,
      "dailyMaxCount": 50,
      "maxSingleTransaction": 5000.00,
      "currentUsage": {
        "dailyAmount": 5000.00,
        "dailyCount": 10
      }
    },
    "features": {
      "instantPix": true,
      "scheduledPix": true,
      "recurringPix": false
    }
  },
  "validUntil": "2026-03-01T00:00:00Z",
  "nextReviewAt": "2026-02-22T00:00:00Z"
}
```

**Nota**: Score numérico NÃO é exposto. Apenas nível semântico.

### 8.2 Revalidação Sob Demanda

```http
POST /api/membership/revalidate
Authorization: Bearer {token}
```

**Response 202 Accepted:**
```json
{
  "message": "Revalidação iniciada",
  "estimatedCompletionAt": "2026-02-08T20:50:00Z",
  "trackingId": "rev_123456"
}
```

Rate limit: 1 revalidação por semana.

### 8.3 Histórico de Mudanças (Membro)

```http
GET /api/membership/history?page=1&pageSize=20
Authorization: Bearer {token}
```

**Response 200 OK:**
```json
{
  "items": [
    {
      "changedAt": "2026-01-15T10:30:00Z",
      "fromTier": "C",
      "toTier": "B",
      "reason": "Melhoria no histórico de pagamentos",
      "source": "POLICY_ENGINE"
    }
  ],
  "page": 1,
  "pageSize": 20,
  "totalItems": 5
}
```

**Nota**: Motivos são genéricos e não expõem detalhes de score.

### 8.4 Consulta Administrativa

```http
GET /api/admin/membership/{memberId}
Authorization: Bearer {admin_token}
X-Admin-Role: membership:admin
```

**Response 200 OK:**
```json
{
  "memberId": "123e4567-e89b-12d3-a456-426614174000",
  "plan": "Premium",
  "status": "active",
  "currentTier": "B",
  "scoreDetails": {
    "contextualScore": 68,
    "confidence": 0.85,
    "calculatedAt": "2026-02-01T00:00:00Z",
    "expiresAt": "2026-03-01T00:00:00Z",
    "source": "belvo"
  },
  "paymentState": {
    "lastPaidAt": "2026-02-01T00:00:00Z",
    "overdueCount": 0,
    "consecutivePayments": 6
  },
  "behaviorSignals": {
    "suspiciousActivityCount": 0,
    "rateLimitViolations": 2
  },
  "lastPolicyDecision": {
    "decidedAt": "2026-02-01T00:00:00Z",
    "policyVersion": "1.0.0",
    "reason": "Score padrão, confiança alta"
  }
}
```

### 8.5 Override Manual (Admin)

```http
POST /api/admin/membership/{memberId}/override
Authorization: Bearer {admin_token}
X-Admin-Role: membership:admin
Content-Type: application/json

{
  "tier": "A",
  "reason": "Cliente VIP - aprovação comercial",
  "durationDays": 90
}
```

**Response 200 OK:**
```json
{
  "overrideId": "ovr_123456",
  "appliedAt": "2026-02-08T20:45:00Z",
  "expiresAt": "2026-05-08T20:45:00Z",
  "previousTier": "B",
  "newTier": "A"
}
```

## 9. Segurança, Ética e Anti-Gaming

### 9.1 O Que o Usuário Vê vs Interno

| Informação | Usuário | Admin |
|------------|---------|-------|
| Tier (A/B/C) | ✅ Nome semântico ("Confiável", "Padrão") | ✅ Código + nome |
| Score numérico | ❌ NUNCA | ✅ Valor exato |
| Confidence | ❌ NUNCA | ✅ Valor exato |
| Motivo da mudança | ✅ Genérico ("melhoria no histórico") | ✅ Detalhado |
| Próxima avaliação | ✅ Data aproximada | ✅ Data exata |
| Override ativo | ❌ NUNCA | ✅ Sim |

### 9.2 Limites de Transparência

**Transparência adequada:**
- "Seu nível de acesso é Padrão"
- "Próxima avaliação em aproximadamente 2 semanas"
- "Seus limites atuais são..."

**Evitar:**
- "Seu score é 68/100"
- "Você precisa de +7 pontos para subir de nível"
- "Seu score expira em 3 dias"

**Justificativa:**
- Evita gaming do sistema
- Reduz ansiedade do usuário
- Protege privacidade financeira
- Previne engenharia reversa das regras

### 9.3 Proteções Contra Gaming

**1. Cooldowns:**
- Revalidação manual: 1x por semana
- Override manual: Mínimo 30 dias entre upgrades

**2. Histerese:**
- Margem de 3-5 pontos para mudanças de Tier
- Grace period em downgrades

**3. Detecção de padrões suspeitos:**
```typescript
interface SuspiciousPattern {
  multipleRevalidations: boolean;      // > 3 tentativas em 7 dias
  rapidScoreChanges: boolean;          // Score varia > 20 pontos em < 7 dias
  syntheticTransactions: boolean;      // Padrão de transações artificial
  consentRevocationAbuse: boolean;     // Revoga e reautoriza Open Finance repetidamente
}
```

**4. Rate limiting:**
- Endpoint de revalidação: 1 req/semana
- Consulta de entitlements: 100 req/dia
- Override admin: Auditoria obrigatória

**5. Auditoria:**
- Todas decisões de Policy Engine são registradas
- Overrides manuais requerem justificativa
- Mudanças fora do padrão geram alertas

### 9.4 Princípios Éticos

1. **Não discriminação**: Tier baseado em comportamento financeiro observável, não em características pessoais.

2. **Reversibilidade**: Toda decisão pode ser revertida ou explicada.

3. **Proporcionalidade**: Restrições proporcionais ao risco, não punitivas.

4. **Consentimento**: Open Finance requer consentimento explícito e renovável.

5. **Direito ao esquecimento**: Histórico negativo não persiste indefinidamente.

6. **Explicabilidade**: Toda mudança tem justificativa registrada (internamente).

### 9.5 Compliance e Regulação

**LGPD (Lei Geral de Proteção de Dados):**
- Score contextual é dado pessoal sensível
- Requer consentimento específico
- Sujeito a direito de acesso e portabilidade
- Deve ter base legal clara (execução de contrato)

**Open Finance (BACEN):**
- Consentimento tem validade de 12 meses
- Dados financeiros não podem ser compartilhados com terceiros
- Score deve ser calculado localmente

**PCI DSS (se aplicável):**
- Entitlements não devem expor dados de pagamento
- Logs devem ser criptografados

## 10. Fluxo de Implementação Sugerido

### Fase 1: Fundação
1. Criar entidades (Membership, MembershipHistory, PolicyDecision)
2. Migrations do banco de dados
3. Serviço base de Membership (CRUD)

### Fase 2: Policy Engine
1. Implementar PolicyEngineService
2. Regras de decisão (score → tier)
3. Histerese e cooldowns
4. Versionamento de políticas

### Fase 3: Integração
1. Webhook Asaas → Membership status
2. Belvo score → Membership tier
3. Scheduler para avaliações periódicas

### Fase 4: API
1. Endpoints de consulta (membro)
2. Endpoints administrativos
3. Override manual

### Fase 5: Validação
1. Testes unitários (Policy Engine)
2. Testes de integração (fluxos completos)
3. Testes de carga (performance)

---

## Resumo Executivo

Este sistema de Membership Dinâmico oferece:

✅ **Automação**: Ajuste contínuo de acesso sem intervenção manual  
✅ **Privacidade**: Score contextual nunca exposto ao usuário  
✅ **Auditabilidade**: Todas decisões registradas e rastreáveis  
✅ **Flexibilidade**: Políticas versionadas e ajustáveis  
✅ **Ética**: Transparência adequada sem gaming  
✅ **Compliance**: Alinhado com LGPD e Open Finance  

**Próximos passos**: Implementação das entidades e serviços conforme Fase 1-5.
