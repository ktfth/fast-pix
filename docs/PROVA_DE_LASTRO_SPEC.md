# Especificação: Prova de Lastro (Proof of Backing)

**Versão:** 1.0.0  
**Data:** 2026-02-08  
**Status:** Specification  
**Arquitetura:** ASP.NET Core BFF + Open Finance (Belvo) + OIDC (Keycloak)

---

## Índice

1. [Definição do Conceito de Prova de Lastro](#1-definição-do-conceito-de-prova-de-lastro)
2. [Contextos de Aplicação e Critérios Variáveis](#2-contextos-de-aplicação-e-critérios-variáveis)
3. [Fontes de Dados e Sinais Abstratos de Lastro](#3-fontes-de-dados-e-sinais-abstratos-de-lastro)
4. [Estados da Prova e Ciclo de Vida](#4-estados-da-prova-e-ciclo-de-vida)
5. [Contrato de Saída (Payload Público)](#5-contrato-de-saída-payload-público)
6. [Prova como Credencial Verificável (Claims/Tokens)](#6-prova-como-credencial-verificável-claimstokens)
7. [Revalidação, Expiração e Revogação](#7-revalidação-expiração-e-revogação)
8. [Integração com Score Privado e Membership](#8-integração-com-score-privado-e-membership)
9. [Modelo de Dados (Alto Nível) e Auditoria](#9-modelo-de-dados-alto-nível-e-auditoria)
10. [Blindagem Ética, Jurídica e Anti-Gaming](#10-blindagem-ética-jurídica-e-anti-gaming)
11. [Observabilidade e Métricas Essenciais](#11-observabilidade-e-métricas-essenciais)

---

## 1. Definição do Conceito de Prova de Lastro

### 1.1. O que É

**Prova de Lastro** é uma credencial verificável digital que atesta a coerência econômica de um indivíduo para um contexto específico e delimitado, sem expor dados financeiros brutos ou gerar scores públicos.

### 1.2. O que NÃO É

- **Não é score de crédito:** Não gera pontuação numérica comparável entre indivíduos
- **Não é relatório financeiro:** Não expõe saldo, renda ou transações
- **Não é decisão automatizada final:** É insumo para decisão contextual, não veredito irreversível
- **Não é classificação de valor humano:** Atesta apenas sustentação econômica em contexto específico

### 1.3. Características Fundamentais

- **CONTEXTUAL:** Válida apenas para o contexto que a gerou (ex: comunidade X, programa Y)
- **TEMPORAL:** Possui data de emissão, validade e expiração
- **REVOGÁVEL:** Pode ser invalidada a qualquer momento pelo emissor ou titular
- **PRIVADA:** Não é publicada em registros públicos; compartilhamento é controlado pelo titular
- **ABSTRATA:** Usa classificações semânticas e sinais indiretos, não valores monetários

### 1.4. Propósito

Permitir que um indivíduo comprove sustentação econômica em ambientes de confiança contextual (memberships, comunidades, programas sociais) sem se expor a:
- Vazamento de dados financeiros sensíveis
- Discriminação por renda ou patrimônio absoluto
- Scoring permanente em bureaus de crédito

---

## 2. Contextos de Aplicação e Critérios Variáveis

### 2.1. Contextos Suportados

Cada contexto define seus próprios critérios de lastro:

| Contexto | Descrição | Critérios Base |
|----------|-----------|----------------|
| `community-membership` | Entrada em comunidade fechada com contribuição mensal | Capacidade de sustentar contribuição recorrente por 6 meses |
| `social-program` | Programa de microcrédito social | Histórico de movimentação positiva e regularidade de receitas |
| `housing-coop` | Cooperativa habitacional | Capacidade de comprometimento a longo prazo (24+ meses) |
| `event-deposit` | Depósito caução para evento | Disponibilidade pontual de valor equivalente |

### 2.2. Parâmetros por Contexto

Cada contexto recebe parâmetros específicos na solicitação:

```json
{
  "context": "community-membership",
  "parameters": {
    "monthlyCommitment": 150.00,
    "durationMonths": 6,
    "currency": "BRL"
  }
}
```

### 2.3. Pesos e Sinais por Contexto

Os contextos ajustam quais sinais abstratos pesam mais na decisão:

**Exemplo: `community-membership`**
- Regularidade de receitas: **peso 40%**
- Histórico de movimentação positiva: **peso 30%**
- Margem de segurança (buffer): **peso 30%**

**Exemplo: `social-program`**
- Inclusão financeira (diversidade de fontes): **peso 35%**
- Estabilidade (volatilidade baixa): **peso 35%**
- Tendência positiva (últimos 3 meses): **peso 30%**

---

## 3. Fontes de Dados e Sinais Abstratos de Lastro

### 3.1. Fontes de Dados

- **Open Finance (Belvo):** Saldos agregados, histórico de transações, padrões de movimentação
- **Keycloak:** Identidade verificada, roles, histórico de autenticação
- **Sistema de Membership:** Engajamento, contribuições anteriores, reputação na comunidade
- **Declarações do titular:** Expectativa de renda futura, comprometimentos existentes (autodeclarado)

### 3.2. Sinais Abstratos (Não Expõem Valores)

#### 3.2.1. Regularidade de Receitas
- **Classificação:** `alta`, `média`, `baixa`, `irregular`
- **Extração:** Frequência de entradas positivas nos últimos 90 dias
- **Não expõe:** Valor monetário das receitas

#### 3.2.2. Margem de Segurança
- **Classificação:** `confortável`, `adequada`, `justa`, `insuficiente`
- **Cálculo:** Razão entre saldo agregado e compromisso solicitado (sem expor os valores)
- **Exemplo:** Margem > 300% = confortável; 150%-300% = adequada; 100%-150% = justa; < 100% = insuficiente

#### 3.2.3. Estabilidade Financeira
- **Classificação:** `estável`, `moderada`, `volátil`
- **Extração:** Coeficiente de variação do saldo médio nos últimos 90 dias
- **Não expõe:** Saldos absolutos

#### 3.2.4. Diversidade de Fontes
- **Classificação:** `diversificada`, `concentrada`, `única`
- **Extração:** Número de origens distintas de receitas (ex: salário + freelance + investimentos)
- **Não expõe:** Quais são as fontes nem seus valores

#### 3.2.5. Tendência Recente
- **Classificação:** `crescente`, `estável`, `decrescente`
- **Extração:** Comparação de saldo médio dos últimos 30 dias vs. 60-90 dias anteriores
- **Não expõe:** Valores absolutos ou taxas de crescimento

#### 3.2.6. Histórico de Compromissos
- **Classificação:** `pontual`, `atrasado-ocasional`, `inadimplente`
- **Fonte:** Histórico de pagamentos recorrentes via Open Finance (água, luz, aluguel)
- **Não expõe:** Valores pagos nem identidade dos credores

### 3.3. Agregação de Sinais

Os sinais são combinados em um modelo de decisão específico por contexto:

```
Decisão = f(Regularidade, Margem, Estabilidade, Diversidade, Tendência, Histórico, Parâmetros_Contexto)
```

O resultado não é um score numérico único, mas uma **classificação de lastro contextual**.

---

## 4. Estados da Prova e Ciclo de Vida

### 4.1. Estados Possíveis

| Estado | Descrição | Pode transitar para |
|--------|-----------|---------------------|
| `draft` | Solicitação iniciada, dados sendo coletados | `pending-validation`, `cancelled` |
| `pending-validation` | Aguardando validação de dados do Open Finance | `analysing`, `failed` |
| `analysing` | Análise de sinais em andamento | `issued`, `rejected` |
| `issued` | Prova emitida com sucesso | `active`, `expired`, `revoked` |
| `active` | Prova válida e utilizável | `expired`, `revoked`, `suspended` |
| `suspended` | Temporariamente inativa (por titular ou emissor) | `active`, `revoked` |
| `expired` | Prazo de validade expirado | `renewable` |
| `revoked` | Cancelada permanentemente | *(final)* |
| `rejected` | Não cumpriu critérios mínimos | *(final)* |
| `failed` | Erro técnico na geração | *(tentável novamente)* |

### 4.2. Transições de Estado

```
  [draft] 
    ↓
  [pending-validation] 
    ↓
  [analysing] 
    ↓ (aprovado)        ↓ (rejeitado)
  [issued]             [rejected]
    ↓
  [active] ←→ [suspended]
    ↓
  [expired] → [renewable]
    ↓
  [revoked]
```

### 4.3. Eventos de Auditoria

Toda transição de estado gera evento auditável:

```json
{
  "eventId": "evt_abc123",
  "proofId": "proof_xyz789",
  "eventType": "state_transition",
  "fromState": "analysing",
  "toState": "issued",
  "triggeredBy": "system|user:{userId}|admin:{adminId}",
  "reason": "criteria_met",
  "timestamp": "2026-02-08T10:30:00Z"
}
```

---

## 5. Contrato de Saída (Payload Público)

### 5.1. Formato da Prova Emitida

A prova emitida é retornada em formato JSON estruturado:

```json
{
  "proofId": "proof_abc123xyz",
  "issuedAt": "2026-02-08T10:00:00Z",
  "expiresAt": "2026-08-08T10:00:00Z",
  "status": "active",
  "context": {
    "type": "community-membership",
    "name": "Comunidade Economia Solidária XYZ",
    "contextId": "ctx_community_123"
  },
  "subject": {
    "type": "individual",
    "identityProvider": "keycloak",
    "subjectId": "sub_user_456",
    "verifiedAt": "2026-02-08T09:50:00Z"
  },
  "assessment": {
    "conclusion": "ADEQUATE_BACKING",
    "confidence": "high",
    "signals": {
      "regularityOfIncome": "high",
      "safetyMargin": "adequate",
      "financialStability": "stable",
      "sourceDiversity": "diversified",
      "recentTrend": "growing",
      "commitmentHistory": "punctual"
    },
    "contextualFit": {
      "monthlyCommitment": "supported",
      "duration": "6 months",
      "riskLevel": "low"
    }
  },
  "limitations": [
    "Valid only for the specified context",
    "Does not represent creditworthiness for other contexts",
    "Subject to periodic revalidation"
  ],
  "issuer": {
    "name": "FastPix Proof of Backing Service",
    "did": "did:web:fastpix.com:issuer",
    "publicKeyJwk": {
      "kty": "RSA",
      "kid": "key_20260208",
      "use": "sig"
    }
  },
  "revocationEndpoint": "https://api.fastpix.com/proofs/revoke/{proofId}",
  "verificationEndpoint": "https://api.fastpix.com/proofs/verify/{proofId}"
}
```

### 5.2. O que NÃO Aparece no Payload

- ❌ Valores monetários absolutos (saldo, renda, patrimônio)
- ❌ CPF/CNPJ completo (apenas hash ou identificador anônimo)
- ❌ Instituições financeiras conectadas
- ❌ Detalhes de transações ou extratos
- ❌ Endereços ou localizações
- ❌ Dados demográficos não essenciais

### 5.3. Compartilhamento Controlado

O titular pode gerar um **proof token** temporário para apresentar a prova a terceiros:

```
POST /api/proofs/{proofId}/share
{
  "recipient": "recipient_org_id",
  "validForMinutes": 15,
  "includeSignals": true
}
```

Resposta:
```json
{
  "shareToken": "token_share_abc123",
  "expiresAt": "2026-02-08T10:15:00Z",
  "verificationUrl": "https://api.fastpix.com/proofs/verify/{shareToken}"
}
```

---

## 6. Prova como Credencial Verificável (Claims/Tokens)

### 6.1. Formato de Credencial Verificável (W3C)

A prova pode ser exportada como Verifiable Credential (VC) W3C:

```json
{
  "@context": [
    "https://www.w3.org/2018/credentials/v1",
    "https://fastpix.com/contexts/proof-of-backing/v1"
  ],
  "id": "https://api.fastpix.com/credentials/proof_abc123xyz",
  "type": ["VerifiableCredential", "ProofOfBackingCredential"],
  "issuer": "did:web:fastpix.com:issuer",
  "issuanceDate": "2026-02-08T10:00:00Z",
  "expirationDate": "2026-08-08T10:00:00Z",
  "credentialSubject": {
    "id": "did:key:subject_456",
    "proofOfBacking": {
      "context": "community-membership",
      "contextId": "ctx_community_123",
      "assessment": "ADEQUATE_BACKING",
      "confidence": "high",
      "issuedFor": {
        "commitment": {
          "type": "monthly-recurring",
          "duration": "6 months"
        }
      }
    }
  },
  "proof": {
    "type": "RsaSignature2018",
    "created": "2026-02-08T10:00:01Z",
    "proofPurpose": "assertionMethod",
    "verificationMethod": "did:web:fastpix.com:issuer#key-1",
    "jws": "eyJhbGc...signature..."
  }
}
```

### 6.2. Claims JWT (para integração com sistemas legados)

Alternativamente, a prova pode ser emitida como JWT:

```
Header:
{
  "alg": "RS256",
  "typ": "JWT",
  "kid": "fastpix-issuer-key-1"
}

Payload:
{
  "iss": "https://api.fastpix.com",
  "sub": "user_456",
  "aud": "community_123",
  "exp": 1754668800,
  "iat": 1723132800,
  "jti": "proof_abc123xyz",
  "proof_of_backing": {
    "context": "community-membership",
    "assessment": "ADEQUATE_BACKING",
    "confidence": "high",
    "signals": {
      "regularityOfIncome": "high",
      "safetyMargin": "adequate",
      "financialStability": "stable"
    }
  }
}
```

### 6.3. Integração com Keycloak (OIDC Token Enhancement)

A prova pode ser injetada como claim customizado no ID Token do Keycloak:

**Configuração de Protocol Mapper no Keycloak:**
- Mapper Type: User Attribute
- User Attribute: proof_of_backing_status
- Token Claim Name: proof_backing
- Claim JSON Type: String
- Add to ID token: ON
- Add to access token: ON
- Add to userinfo: ON

Resultado no ID Token:
```json
{
  "sub": "user_456",
  "name": "João Silva",
  "proof_backing": {
    "proofId": "proof_abc123xyz",
    "context": "community-membership",
    "status": "active",
    "assessment": "ADEQUATE_BACKING",
    "expiresAt": "2026-08-08T10:00:00Z"
  }
}
```

---

## 7. Revalidação, Expiração e Revogação

### 7.1. Revalidação Periódica

Provas com longa duração requerem revalidação:

| Duração Original | Período de Revalidação |
|------------------|------------------------|
| < 3 meses | Sem revalidação |
| 3-6 meses | Revalidar a cada 90 dias |
| 6-12 meses | Revalidar a cada 60 dias |
| > 12 meses | Revalidar a cada 30 dias |

**Processo de Revalidação:**
1. Sistema envia notificação 7 dias antes do vencimento
2. Titular consente com nova coleta de dados Open Finance
3. Sistema recalcula sinais abstratos
4. Se critérios ainda cumpridos: prova renovada automaticamente
5. Se critérios não cumpridos: prova expirada, titular notificado

```
POST /api/proofs/{proofId}/revalidate
Authorization: Bearer <token>
{
  "consentOpenFinance": true
}
```

### 7.2. Expiração

Ao expirar, a prova entra em estado `expired` e:
- Não pode mais ser verificada por terceiros
- Pode ser renovada mediante nova análise
- Histórico permanece em auditoria (sem dados sensíveis)

### 7.3. Revogação

**Iniciada pelo Titular:**
```
POST /api/proofs/{proofId}/revoke
Authorization: Bearer <token>
{
  "reason": "no_longer_needed"
}
```

**Iniciada pelo Emissor (casos excepcionais):**
- Suspeita de fraude
- Mudança de critérios do contexto
- Ordem judicial

```
POST /internal/proofs/{proofId}/revoke
x-consumer-key: <internalKey>
{
  "reason": "fraud_suspected",
  "revokedBy": "admin:admin_789"
}
```

**Publicação de Revogação:**
- Endpoint de verificação retorna status `revoked`
- Opcional: Registro em lista de revogação (Revocation List 2020)
- Notificação ao titular via email/SMS

---

## 8. Integração com Score Privado e Membership

### 8.1. Score Privado (Interno, Não Exposto)

Internamente, o sistema pode calcular um score numérico para ordenação e análise, mas este **nunca é exposto** externamente:

```csharp
// INTERNO - Não exposto via API
internal sealed class InternalBackingScore
{
    public decimal NumericScore { get; init; } // 0.0 - 1.0
    public Dictionary<string, decimal> ComponentWeights { get; init; }
    public string RiskBand { get; init; } // "low", "medium", "high"
    
    // Não serializado para JSON público
}
```

### 8.2. Integração com Membership Dinâmico

A prova pode desbloquear ou alterar status de membership:

**Fluxo de Integração:**
1. Usuário solicita entrada em comunidade (membership)
2. Comunidade exige Prova de Lastro com critérios específicos
3. Sistema gera prova para contexto "community-membership"
4. Se prova emitida (ADEQUATE_BACKING):
   - Membership status: pending → active
   - Acesso liberado a recursos da comunidade
5. Revalidação periódica mantém membership ativo
6. Expiração/revogação: membership status → suspended

**Tabela de Estados Mapeados:**

| Proof Status | Membership Status | Ação |
|--------------|-------------------|------|
| `issued` / `active` | `active` | Acesso total |
| `pending-validation` | `pending` | Acesso restrito |
| `suspended` | `suspended` | Acesso bloqueado temporariamente |
| `expired` | `grace-period` | 15 dias para renovar |
| `revoked` | `cancelled` | Acesso removido permanentemente |

### 8.3. Webhook de Notificação

Sistema de Membership pode se inscrever para receber webhooks:

```
POST https://membership-system.com/webhooks/proof-events
x-webhook-signature: <signature>
{
  "event": "proof.status_changed",
  "proofId": "proof_abc123xyz",
  "userId": "user_456",
  "oldStatus": "active",
  "newStatus": "expired",
  "timestamp": "2026-08-08T10:00:00Z"
}
```

---

## 9. Modelo de Dados (Alto Nível) e Auditoria

### 9.1. Entidades Principais

#### 9.1.1. ProofOfBacking

```csharp
public sealed class ProofOfBacking
{
    public Guid Id { get; init; }
    public string ProofId { get; init; } // "proof_abc123xyz"
    
    // Titular
    public Guid UserId { get; init; }
    public string IdentityProvider { get; init; } // "keycloak"
    public string SubjectId { get; init; }
    
    // Contexto
    public string ContextType { get; init; } // "community-membership"
    public string ContextId { get; init; }
    public string ContextName { get; init; }
    public string ContextParameters { get; init; } // JSON serializado
    
    // Estado e Datas
    public ProofStatus Status { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime? IssuedAt { get; init; }
    public DateTime? ExpiresAt { get; init; }
    public DateTime? RevokedAt { get; init; }
    public DateTime? LastRevalidatedAt { get; init; }
    
    // Avaliação (sinais abstratos)
    public string Assessment { get; init; } // "ADEQUATE_BACKING", "INSUFFICIENT_BACKING"
    public string Confidence { get; init; } // "high", "medium", "low"
    public string Signals { get; init; } // JSON serializado
    
    // Fontes de dados (referências, não dados brutos)
    public string? OpenFinanceLinkId { get; init; }
    public DateTime? DataCollectedAt { get; init; }
    
    // Revogação
    public string? RevocationReason { get; init; }
    public string? RevokedBy { get; init; }
    
    // Assinatura (para VC/JWT)
    public string? SignatureJws { get; init; }
    public string? SignatureKeyId { get; init; }
    
    // Navegação
    public Subscriber? Subscriber { get; init; }
    public ICollection<ProofAuditLog> AuditLogs { get; init; }
}

public enum ProofStatus
{
    Draft,
    PendingValidation,
    Analysing,
    Issued,
    Active,
    Suspended,
    Expired,
    Revoked,
    Rejected,
    Failed
}
```

#### 9.1.2. ProofAuditLog

```csharp
public sealed class ProofAuditLog
{
    public Guid Id { get; init; }
    public Guid ProofOfBackingId { get; init; }
    public DateTime Timestamp { get; init; }
    
    public string EventType { get; init; } // "created", "issued", "revoked", etc.
    public string? PreviousState { get; init; }
    public string? NewState { get; init; }
    
    public string TriggeredBy { get; init; } // "system", "user:{id}", "admin:{id}"
    public string? Reason { get; init; }
    public string? IpAddress { get; init; }
    public string? UserAgent { get; init; }
    
    // Dados técnicos (não incluem dados financeiros sensíveis)
    public string? Metadata { get; init; } // JSON serializado
    
    // Navegação
    public ProofOfBacking ProofOfBacking { get; init; }
}
```

#### 9.1.3. ProofContext (Configuração de Contextos)

```csharp
public sealed class ProofContext
{
    public Guid Id { get; init; }
    public string ContextType { get; init; } // "community-membership"
    public string Name { get; init; }
    public string Description { get; init; }
    
    // Critérios e pesos (JSON serializado)
    public string SignalWeights { get; init; }
    public string RequiredParameters { get; init; }
    public string Thresholds { get; init; }
    
    // Configuração de revalidação
    public int ValidityDays { get; init; }
    public int? RevalidationIntervalDays { get; init; }
    
    public bool IsActive { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime? UpdatedAt { get; init; }
}
```

### 9.2. Auditoria Completa

Toda operação sensível é auditada:

| Operação | Dados Auditados |
|----------|----------------|
| Solicitação de prova | userId, contextType, timestamp, ipAddress |
| Coleta de dados Open Finance | linkId (hash), dataSource, timestamp |
| Análise de sinais | sinais calculados (abstratos), decisão, confidence |
| Emissão de prova | proofId, status, expiresAt |
| Compartilhamento | recipient, validForMinutes, timestamp |
| Revalidação | previousStatus, newStatus, signalsChanged |
| Revogação | reason, revokedBy, timestamp |
| Verificação por terceiro | verifierId, timestamp, resultReturned |

### 9.3. Retenção de Dados

| Tipo de Dado | Retenção |
|--------------|----------|
| Prova ativa/válida | Enquanto ativa + 30 dias |
| Prova expirada | 1 ano após expiração |
| Prova revogada | 2 anos após revogação (compliance) |
| Logs de auditoria | 5 anos (requisito legal) |
| Dados brutos Open Finance | **Nunca armazenados** (processados em memória) |

---

## 10. Blindagem Ética, Jurídica e Anti-Gaming

### 10.1. Princípios Éticos

1. **Não discriminação:** Sinais abstratos não correlacionam com raça, gênero, localização ou classe social
2. **Transparência interna:** Decisões são explicáveis internamente (não caixa-preta)
3. **Controle do titular:** Usuário pode revogar prova a qualquer momento
4. **Minimização de dados:** Coletar apenas o essencial, descartar após processamento
5. **Finalidade limitada:** Prova válida apenas para contexto declarado

### 10.2. Conformidade Legal (LGPD/GDPR)

#### 10.2.1. Base Legal

- **Legítimo interesse:** Para gestão de memberships e contratos
- **Consentimento explícito:** Para coleta via Open Finance
- **Cumprimento de obrigação legal:** Para retenção de logs de auditoria

#### 10.2.2. Direitos do Titular (LGPD Art. 18)

| Direito | Implementação |
|---------|---------------|
| Confirmação de existência | `GET /api/proofs/my-proofs` |
| Acesso aos dados | `GET /api/proofs/{proofId}` (titular visualiza própria prova) |
| Correção de dados | Não aplicável (dados são derivados, não inseridos) |
| Anonimização, bloqueio ou eliminação | `POST /api/proofs/{proofId}/revoke` |
| Portabilidade | Exportação em JSON/VC-W3C |
| Informação sobre compartilhamento | `GET /api/proofs/{proofId}/share-history` |
| Revogação de consentimento | `POST /api/open-finance/revoke-consent` |

#### 10.2.3. Privacidade por Design

- **Pseudonimização:** Uso de `subjectId` em vez de CPF/nome
- **Criptografia em trânsito:** TLS 1.3
- **Criptografia em repouso:** Chaves geridas por Azure Key Vault ou similar
- **Segregação de dados:** Dados sensíveis em schema separado

### 10.3. Anti-Gaming (Prevenção de Fraude)

#### 10.3.1. Detecção de Anomalias

- **Solicitações repetidas:** Limitar a 3 solicitações por contexto em 30 dias
- **Múltiplos links Open Finance:** Validar se linkId já foi usado em outra prova ativa
- **Sinais inconsistentes:** Detectar discrepância entre dados autodeclarados e Open Finance
- **Velocidade suspeita:** Flagrar solicitações de múltiplos contextos em curto período

#### 10.3.2. Validação de Identidade

- **Identity Proofing:** Integrar com Keycloak + verificação de CPF/biometria (futuro)
- **Liveness detection:** Para renovações de provas de alto valor
- **Consistência temporal:** Verificar que dados Open Finance não são muito antigos (max 7 dias)

#### 10.3.3. Rate Limiting por Contexto

**Por usuário:**
- Max 3 solicitações por contexto em 30 dias
- Max 10 provas ativas simultaneamente
- Max 5 revalidações por dia (para evitar abuso)

**Por contexto:**
- Max 1000 provas emitidas por dia (ajustável)

#### 10.3.4. Quarentena e Revisão Manual

Provas em situações suspeitas entram em estado `under-review`:

```json
{
  "status": "under-review",
  "reason": "anomaly_detected:multiple_links",
  "reviewBy": "2026-02-10T10:00:00Z",
  "blockedUntil": "manual_approval"
}
```

### 10.4. Limitações Explícitas

Toda prova emitida inclui disclaimers:

```json
{
  "limitations": [
    "This proof is valid only for the specified context",
    "It does not constitute a credit score or financial recommendation",
    "The holder may revoke this proof at any time",
    "The issuer reserves the right to revoke in case of fraud or misuse",
    "This proof does not guarantee approval or acceptance by third parties",
    "Past economic coherence does not predict future performance"
  ]
}
```

---

## 11. Observabilidade e Métricas Essenciais

### 11.1. Métricas de Negócio

#### 11.1.1. Volumetria

- `proofs_requested_total` (counter): Total de solicitações de prova
- `proofs_issued_total` (counter, labels: contextType, assessment)
- `proofs_rejected_total` (counter, labels: contextType, reason)
- `proofs_revoked_total` (counter, labels: reason, revokedBy)
- `proofs_expired_total` (counter)
- `proofs_revalidated_total` (counter, labels: contextType, outcome)

#### 11.1.2. Taxa de Sucesso

- `proof_issuance_rate` (gauge): % de solicitações que resultam em emissão
- `proof_rejection_reasons` (counter, labels: reason)
- `proof_average_lifetime_days` (histogram)

#### 11.1.3. Uso e Compartilhamento

- `proof_verifications_total` (counter, labels: contextType): Verificações por terceiros
- `proof_shares_total` (counter): Tokens de compartilhamento gerados
- `proof_share_verifications_total` (counter): Usos de tokens de compartilhamento

### 11.2. Métricas Técnicas

#### 11.2.1. Performance

- `proof_analysis_duration_seconds` (histogram, labels: contextType)
- `open_finance_data_collection_duration_seconds` (histogram)
- `proof_signature_duration_ms` (histogram)

#### 11.2.2. Integrações Externas

- `belvo_api_calls_total` (counter, labels: endpoint, status)
- `belvo_api_errors_total` (counter, labels: errorType)
- `keycloak_token_validations_total` (counter, labels: outcome)

#### 11.2.3. Filas e Processamento

- `proof_requests_queue_length` (gauge): Solicitações aguardando processamento
- `proof_revalidation_queue_length` (gauge)

### 11.3. Alertas Críticos

| Alerta | Condição | Severidade |
|--------|----------|------------|
| `ProofIssuanceRateLow` | Taxa de emissão < 70% por 1h | Warning |
| `ProofAnalysisTimeout` | Duração > 30s em 5% das análises | Warning |
| `BelvoAPIDown` | 10 erros consecutivos | Critical |
| `AnomalyDetectionTriggered` | > 50 anomalias em 1h | Warning |
| `HighRevocationRate` | > 20% de provas revogadas em 24h | Critical |
| `ProofVerificationFailing` | Verificações falhando > 10% | Critical |

### 11.4. Dashboards Recomendados (Grafana)

#### 11.4.1. Dashboard "Proof of Backing - Overview"

- Total de provas ativas por contexto (gráfico de pizza)
- Taxa de emissão vs. rejeição (linha temporal)
- Top 5 razões de rejeição (barra horizontal)
- Distribuição de confidence levels (histogram)
- Tempo médio de análise (gauge)

#### 11.4.2. Dashboard "Proof of Backing - Health"

- Status das integrações (Belvo, Keycloak) - semáforos
- Latência p95 de APIs (gráfico de linha)
- Taxa de erro por endpoint (heatmap)
- Fila de processamento (gauge em tempo real)

#### 11.4.3. Dashboard "Proof of Backing - Security"

- Anomalias detectadas por tipo (time series)
- Provas em revisão manual (gauge)
- Taxa de revogação por razão (stacked bar)
- Tentativas de verificação de provas revogadas (counter)

### 11.5. Tracing Distribuído (Jaeger)

Toda operação de prova gera trace completo:

```
Trace: proof_issuance (proofId: proof_abc123xyz)
├─ Span: validate_user_identity (duration: 120ms)
├─ Span: collect_open_finance_data (duration: 1850ms)
│   ├─ Span: belvo_api_call:balances (duration: 1200ms)
│   └─ Span: belvo_api_call:transactions (duration: 600ms)
├─ Span: calculate_abstract_signals (duration: 340ms)
│   ├─ Span: calculate_regularity (duration: 80ms)
│   ├─ Span: calculate_safety_margin (duration: 60ms)
│   └─ Span: calculate_stability (duration: 200ms)
├─ Span: apply_context_rules (contextType: community-membership, duration: 95ms)
├─ Span: generate_credential (duration: 180ms)
│   └─ Span: sign_jwt (duration: 120ms)
└─ Span: persist_proof (duration: 75ms)
```

### 11.6. Logs Estruturados

Formato JSON com campos obrigatórios:

```json
{
  "timestamp": "2026-02-08T10:30:15.234Z",
  "level": "INFO",
  "traceId": "trace_abc123",
  "spanId": "span_xyz789",
  "operation": "proof.issue",
  "proofId": "proof_abc123xyz",
  "userId": "user_456",
  "contextType": "community-membership",
  "assessment": "ADEQUATE_BACKING",
  "duration_ms": 2660,
  "status": "success",
  "message": "Proof of Backing issued successfully"
}
```

**Campos sensíveis NUNCA logados:**
- Valores monetários reais
- CPF/CNPJ completos
- Tokens de acesso completos (apenas sufixos)
- Dados de transações

---

## 12. Endpoints da API

### 12.1. Solicitação de Prova

```http
POST /api/proofs/request
Authorization: Bearer <token>
Content-Type: application/json

{
  "contextType": "community-membership",
  "contextId": "ctx_community_123",
  "parameters": {
    "monthlyCommitment": 150.00,
    "durationMonths": 6,
    "currency": "BRL"
  },
  "openFinanceLinkId": "link_belvo_abc",
  "consentTermsAccepted": true
}
```

**Resposta (202 Accepted):**
```json
{
  "proofId": "proof_abc123xyz",
  "status": "pending-validation",
  "estimatedCompletionTime": "2026-02-08T10:05:00Z",
  "message": "Proof request received and is being processed"
}
```

### 12.2. Consultar Status da Prova

```http
GET /api/proofs/{proofId}
Authorization: Bearer <token>
```

**Resposta (200 OK):** Ver seção 5.1 (Formato da Prova Emitida)

### 12.3. Listar Minhas Provas

```http
GET /api/proofs/my-proofs?status=active&page=1&pageSize=20
Authorization: Bearer <token>
```

**Resposta (200 OK):**
```json
{
  "proofs": [
    {
      "proofId": "proof_abc123xyz",
      "contextType": "community-membership",
      "status": "active",
      "issuedAt": "2026-02-08T10:00:00Z",
      "expiresAt": "2026-08-08T10:00:00Z"
    }
  ],
  "pagination": {
    "page": 1,
    "pageSize": 20,
    "totalCount": 5,
    "totalPages": 1
  }
}
```

### 12.4. Compartilhar Prova

```http
POST /api/proofs/{proofId}/share
Authorization: Bearer <token>
Content-Type: application/json

{
  "recipient": "org_community_123",
  "validForMinutes": 15,
  "includeSignals": true
}
```

**Resposta (201 Created):**
```json
{
  "shareToken": "token_share_abc123",
  "expiresAt": "2026-02-08T10:15:00Z",
  "verificationUrl": "https://api.fastpix.com/proofs/verify/token_share_abc123"
}
```

### 12.5. Verificar Prova (Terceiros)

```http
GET /api/proofs/verify/{shareToken}
Authorization: Bearer <token>
```

**Resposta (200 OK):** Retorna payload da prova (seção 5.1)

### 12.6. Revogar Prova

```http
POST /api/proofs/{proofId}/revoke
Authorization: Bearer <token>
Content-Type: application/json

{
  "reason": "no_longer_needed"
}
```

**Resposta (200 OK):**
```json
{
  "proofId": "proof_abc123xyz",
  "status": "revoked",
  "revokedAt": "2026-02-08T11:00:00Z",
  "message": "Proof successfully revoked"
}
```

### 12.7. Revalidar Prova

```http
POST /api/proofs/{proofId}/revalidate
Authorization: Bearer <token>
Content-Type: application/json

{
  "consentOpenFinance": true
}
```

**Resposta (200 OK):**
```json
{
  "proofId": "proof_abc123xyz",
  "status": "active",
  "revalidatedAt": "2026-02-08T11:30:00Z",
  "expiresAt": "2026-08-08T11:30:00Z",
  "message": "Proof successfully revalidated"
}
```

### 12.8. Exportar como Verifiable Credential

```http
GET /api/proofs/{proofId}/export?format=vc-w3c
Authorization: Bearer <token>
```

**Resposta (200 OK):** Ver seção 6.1 (Formato de Credencial Verificável W3C)

### 12.9. Histórico de Compartilhamento

```http
GET /api/proofs/{proofId}/share-history
Authorization: Bearer <token>
```

**Resposta (200 OK):**
```json
{
  "proofId": "proof_abc123xyz",
  "shares": [
    {
      "shareToken": "token_share_abc123",
      "recipient": "org_community_123",
      "sharedAt": "2026-02-08T10:00:00Z",
      "expiresAt": "2026-02-08T10:15:00Z",
      "verifiedCount": 2
    }
  ]
}
```

---

## 13. Implementação Técnica (Guia Resumido)

### 13.1. Serviços C# a Implementar

```csharp
namespace FastPixBff.Services;

/// <summary>
/// Interface principal para gestão de Provas de Lastro.
/// </summary>
public interface IProofOfBackingService
{
    /// <summary>
    /// Solicita criação de uma nova prova de lastro.
    /// </summary>
    Task<ProofRequestResponse> RequestProofAsync(
        ProofRequest request, 
        string userId, 
        CancellationToken ct = default);
    
    /// <summary>
    /// Busca uma prova de lastro por ID.
    /// </summary>
    Task<ProofOfBacking?> GetProofAsync(
        string proofId, 
        string userId, 
        CancellationToken ct = default);
    
    /// <summary>
    /// Lista todas as provas de um usuário.
    /// </summary>
    Task<ProofListResponse> ListUserProofsAsync(
        string userId,
        ProofStatus? status,
        int page,
        int pageSize,
        CancellationToken ct = default);
    
    /// <summary>
    /// Gera token de compartilhamento temporário.
    /// </summary>
    Task<ProofShareToken> ShareProofAsync(
        string proofId, 
        ShareRequest request, 
        string userId, 
        CancellationToken ct = default);
    
    /// <summary>
    /// Revoga uma prova de lastro.
    /// </summary>
    Task<bool> RevokeProofAsync(
        string proofId, 
        string reason, 
        string userId, 
        CancellationToken ct = default);
    
    /// <summary>
    /// Revalida uma prova existente.
    /// </summary>
    Task<ProofOfBacking> RevalidateProofAsync(
        string proofId, 
        string userId, 
        CancellationToken ct = default);
}

/// <summary>
/// Interface para análise de sinais abstratos de lastro.
/// </summary>
public interface IBackingSignalAnalyzer
{
    /// <summary>
    /// Analisa dados do Open Finance e extrai sinais abstratos.
    /// </summary>
    Task<Dictionary<string, string>> AnalyzeSignalsAsync(
        OpenFinanceData data, 
        ProofContext context, 
        CancellationToken ct = default);
}

/// <summary>
/// Interface para motor de decisão contextual.
/// </summary>
public interface IContextualDecisionEngine
{
    /// <summary>
    /// Avalia sinais abstratos contra critérios do contexto.
    /// </summary>
    Task<(string Assessment, string Confidence)> EvaluateAsync(
        Dictionary<string, string> signals,
        ProofContext context,
        CancellationToken ct = default);
}

/// <summary>
/// Interface para geração de credenciais verificáveis.
/// </summary>
public interface ICredentialIssuer
{
    /// <summary>
    /// Emite Verifiable Credential (W3C).
    /// </summary>
    Task<string> IssueVerifiableCredentialAsync(
        ProofOfBacking proof, 
        CancellationToken ct = default);
    
    /// <summary>
    /// Emite JWT assinado.
    /// </summary>
    Task<string> IssueJwtAsync(
        ProofOfBacking proof, 
        CancellationToken ct = default);
}
```

### 13.2. Estrutura de Diretórios Sugerida

```
FastPixBff/
├── Services/
│   ├── ProofOfBackingService.cs
│   ├── BackingSignalAnalyzer.cs
│   ├── ContextualDecisionEngine.cs
│   └── CredentialIssuer.cs
├── Entities/
│   ├── ProofOfBacking.cs
│   ├── ProofAuditLog.cs
│   └── ProofContext.cs
├── Models/
│   ├── ProofRequest.cs
│   ├── ProofRequestResponse.cs
│   ├── ProofShareToken.cs
│   ├── ProofListResponse.cs
│   └── OpenFinanceData.cs
├── Data/
│   └── Configurations/
│       ├── ProofOfBackingConfiguration.cs
│       ├── ProofAuditLogConfiguration.cs
│       └── ProofContextConfiguration.cs
└── Migrations/
    └── [timestamp]_AddProofOfBackingTables.cs
```

### 13.3. Configuração (appsettings.json)

```json
{
  "ProofOfBacking": {
    "Issuer": {
      "Name": "FastPix Proof of Backing Service",
      "Did": "did:web:fastpix.com:issuer",
      "SigningKeyPath": "/keys/proof-signing-key.pem"
    },
    "DefaultValidity": {
      "Days": 180,
      "RevalidationIntervalDays": 60
    },
    "RateLimits": {
      "RequestsPerUserPerMonth": 10,
      "MaxActiveProofsPerUser": 10,
      "MaxRevalidationsPerDay": 5
    },
    "AntiGaming": {
      "EnableAnomalyDetection": true,
      "MaxContextRequestsPerMonth": 3
    },
    "Webhooks": {
      "Enabled": true,
      "SignatureSecret": "your-webhook-secret"
    }
  }
}
```

### 13.4. Integração com Componentes Existentes

#### 13.4.1. BelvoService
Reutilizar para coleta de dados Open Finance:

```csharp
// Usar método existente ValidateCapacityAsync
// Adicionar método para buscar histórico de transações
Task<TransactionHistory> GetTransactionHistoryAsync(
    string linkId, 
    DateTime fromDate, 
    DateTime toDate, 
    CancellationToken ct);
```

#### 13.4.2. ChargeService
Pode ser invocado em conjunto com prova em fluxos de pagamento:

```csharp
// Validar prova de lastro antes de criar cobrança
if (request.RequiresProofOfBacking)
{
    var proof = await _proofService.GetProofAsync(request.ProofId, userId, ct);
    if (proof == null || proof.Status != ProofStatus.Active)
        throw new ProofOfBackingRequiredException();
}
```

#### 13.4.3. FastPixDbContext
Adicionar DbSets:

```csharp
public DbSet<ProofOfBacking> ProofsOfBacking { get; set; }
public DbSet<ProofAuditLog> ProofAuditLogs { get; set; }
public DbSet<ProofContext> ProofContexts { get; set; }
```

#### 13.4.4. Keycloak
Adicionar custom claim via Protocol Mapper:
- Nome: `proof_backing`
- Tipo: User Attribute
- Incluir em ID token e Access token

---

## 14. Roadmap de Implementação

### Fase 1: MVP (2-3 sprints)
- [ ] Modelo de dados e migrações
- [ ] Serviço de análise de sinais abstratos (1 contexto: `community-membership`)
- [ ] Endpoints de solicitação e consulta de prova
- [ ] Integração básica com Belvo (reutilizar BelvoService)
- [ ] Formato de saída JSON (sem VC/JWT ainda)
- [ ] Auditoria básica

### Fase 2: Credenciais Verificáveis (1-2 sprints)
- [ ] Geração de Verifiable Credential (W3C)
- [ ] Assinatura JWT com RS256
- [ ] Integração com Keycloak (custom claim)
- [ ] Endpoint de verificação por terceiros

### Fase 3: Lifecycle Completo (2 sprints)
- [ ] Revalidação automática
- [ ] Revogação (titular e emissor)
- [ ] Compartilhamento com tokens temporários
- [ ] Webhooks para sistemas de membership
- [ ] Notificações (email/SMS)

### Fase 4: Observabilidade e Segurança (1 sprint)
- [ ] Métricas OpenTelemetry
- [ ] Dashboards Grafana
- [ ] Tracing distribuído
- [ ] Detecção de anomalias (anti-gaming)
- [ ] Rate limiting avançado

### Fase 5: Multicontexto (1 sprint)
- [ ] Suporte a múltiplos contextos configuráveis
- [ ] Painel de administração de contextos
- [ ] Pesos e critérios ajustáveis por contexto
- [ ] API de gestão de contextos

---

## 15. Glossário

| Termo | Definição |
|-------|-----------|
| **Prova de Lastro** | Credencial verificável que atesta coerência econômica contextual |
| **Sinal Abstrato** | Classificação semântica de dado financeiro sem expor valor monetário |
| **Contexto** | Ambiente ou finalidade específica para a qual a prova é emitida |
| **Titular** | Indivíduo sobre o qual a prova é emitida e que controla seu compartilhamento |
| **Emissor** | Sistema FastPix que analisa dados e emite a prova |
| **Verificador** | Terceiro que valida a autenticidade de uma prova |
| **Score Privado** | Pontuação numérica interna, nunca exposta |
| **Open Finance** | Ecossistema de compartilhamento seguro de dados financeiros (Brasil) |
| **Verifiable Credential (VC)** | Padrão W3C para credenciais digitais verificáveis |
| **DID (Decentralized Identifier)** | Identificador descentralizado (padrão W3C) |
| **JWT (JSON Web Token)** | Formato compacto de token para transmissão segura de claims |

---

## 16. Referências e Compliance

### 16.1. Padrões e Especificações

- **W3C Verifiable Credentials Data Model:** https://www.w3.org/TR/vc-data-model/
- **W3C Decentralized Identifiers (DIDs):** https://www.w3.org/TR/did-core/
- **RFC 7519 (JWT):** https://datatracker.ietf.org/doc/html/rfc7519
- **RFC 7515 (JWS):** https://datatracker.ietf.org/doc/html/rfc7515
- **OpenID Connect Core 1.0:** https://openid.net/specs/openid-connect-core-1_0.html

### 16.2. Legislação e Compliance

- **LGPD (Lei Geral de Proteção de Dados):** Lei nº 13.709/2018
- **Open Finance Brasil:** https://openbankingbrasil.org.br/
- **BCB (Banco Central do Brasil) - Resolução Conjunta nº 1/2020**

### 16.3. APIs e Integrações

- **Belvo API Documentation:** https://docs.belvo.com/
- **Keycloak Documentation:** https://www.keycloak.org/documentation
- **OpenTelemetry:** https://opentelemetry.io/

### 16.4. Segurança

- **OWASP Top 10:** https://owasp.org/www-project-top-ten/
- **OWASP API Security Top 10:** https://owasp.org/www-project-api-security/

---

## 17. Anexos

### Anexo A: Exemplo Completo de Fluxo

**Cenário:** João deseja entrar em uma comunidade que exige prova de lastro.

1. **Solicitação:**
```http
POST /api/proofs/request
{
  "contextType": "community-membership",
  "contextId": "ctx_eco_solidaria_123",
  "parameters": {
    "monthlyCommitment": 150.00,
    "durationMonths": 6,
    "currency": "BRL"
  },
  "openFinanceLinkId": "link_belvo_joao",
  "consentTermsAccepted": true
}
```

2. **Processamento (interno):**
   - Valida identidade via Keycloak
   - Coleta dados Open Finance via Belvo
   - Calcula sinais abstratos
   - Aplica regras do contexto
   - Emite prova

3. **Prova Emitida:**
```json
{
  "proofId": "proof_joao_abc123",
  "status": "active",
  "assessment": {
    "conclusion": "ADEQUATE_BACKING",
    "confidence": "high",
    "signals": {
      "regularityOfIncome": "high",
      "safetyMargin": "adequate",
      "financialStability": "stable"
    }
  }
}
```

4. **Compartilhamento com Comunidade:**
```http
POST /api/proofs/proof_joao_abc123/share
{
  "recipient": "org_eco_solidaria",
  "validForMinutes": 15
}
```

5. **Verificação pela Comunidade:**
```http
GET /api/proofs/verify/token_share_xyz789
```

6. **Resultado:** João ganha acesso à comunidade.

### Anexo B: Pseudocódigo de Análise de Sinais

```python
def analyze_signals(open_finance_data, context):
    signals = {}
    
    # 1. Regularidade de Receitas
    income_frequency = calculate_income_frequency(
        open_finance_data.transactions,
        last_90_days
    )
    signals["regularityOfIncome"] = classify_frequency(income_frequency)
    # "high" se >= 8 entradas/mês
    # "medium" se 4-7 entradas/mês
    # "low" se 1-3 entradas/mês
    # "irregular" se < 1 entrada/mês
    
    # 2. Margem de Segurança
    available_balance = sum(open_finance_data.balances)
    commitment = context.parameters.monthlyCommitment * context.parameters.durationMonths
    safety_ratio = available_balance / commitment
    signals["safetyMargin"] = classify_safety_margin(safety_ratio)
    # "comfortable" se > 3.0
    # "adequate" se 1.5-3.0
    # "fair" se 1.0-1.5
    # "insufficient" se < 1.0
    
    # 3. Estabilidade Financeira
    balance_history = get_daily_balances(open_finance_data, last_90_days)
    coefficient_of_variation = std_dev(balance_history) / mean(balance_history)
    signals["financialStability"] = classify_stability(coefficient_of_variation)
    # "stable" se CV < 0.2
    # "moderate" se CV 0.2-0.5
    # "volatile" se CV > 0.5
    
    return signals
```

---

**Fim da Especificação v1.0.0**

*Documento preparado para orientar implementação backend, políticas de acesso e evolução do produto FastPix no contexto de Open Finance e sistemas de confiança contextual.*

*Este documento atende aos requisitos de blindagem ética, conformidade legal (LGPD), e design para privacidade e segurança.*
