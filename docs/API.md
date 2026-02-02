# FastPix BFF API - Documentação

## Visão Geral

API BFF (Backend for Frontend) para geração de cobranças Pix utilizando a plataforma Asaas.

**Base URL:**
- Produção: `https://api.fastpix.com`
- Sandbox: `https://sandbox.fastpix.com`
- Local (dotnet run): `http://localhost:5180`
- Local (docker compose): `http://localhost:${APP_PORT}`

**Content-Type:** `application/json`

---

## Autenticação

Os endpoints `/api/*` exigem autenticação via JWT. O token é obtido em
`POST /auth/token` e enviado no header:

```
Authorization: Bearer <token>
```

O webhook é público, mas pode validar o header `asaas-access-token` quando configurado.

**Escopos usados:**
- `charges:read` para leitura
- `charges:write` para criação de cobranças

---

## Endpoints

### Health Check

#### GET /health/live
Verifica se a aplicação está respondendo (liveness probe).

**Response 200:**
```json
{
  "status": "ok"
}
```

---

#### GET /health/ready
Verifica se a aplicação está pronta para receber tráfego (readiness probe).

**Response 200:**
```json
{
  "status": "ready"
}
```

**Response 503:** Aplicação não está pronta (banco indisponível).

---

#### GET /health
Retorna status detalhado de todos os componentes.

**Response 200:**
```json
{
  "status": "Healthy",
  "duration": 150.5,
  "checks": [
    {
      "name": "database",
      "status": "Healthy",
      "duration": 45.2,
      "error": null
    },
    {
      "name": "asaas-api",
      "status": "Healthy",
      "duration": 102.3,
      "error": null
    }
  ]
}
```

---

### Autenticação

#### POST /auth/token
Gera um JWT para acesso aos endpoints protegidos.

**Request Body:**
```json
{
  "clientId": "seu-cliente",
  "clientSecret": "seu-segredo"
}
```

**Response 200:**
```json
{
  "accessToken": "eyJhbGciOiJIUzI1NiIs...",
  "tokenType": "Bearer",
  "expiresIn": 3600
}
```

**Response 401:** Credenciais inválidas

---

### Cobranças Pix

#### POST /api/charges/pix
Cria uma nova cobrança Pix.

**Request Body:**
```json
{
  "name": "João da Silva",
  "cpfCnpj": "12345678901",
  "amount": 150.50,
  "email": "joao@email.com",
  "mobilePhone": "11999999999",
  "description": "Pagamento do pedido #123",
  "externalReference": "PEDIDO-123",
  "dueDate": "2024-12-31"
}
```

| Campo | Tipo | Obrigatório | Descrição |
|-------|------|-------------|-----------|
| name | string | Sim | Nome do cliente (1-200 chars) |
| cpfCnpj | string | Sim | CPF (11 dígitos) ou CNPJ (14 dígitos) |
| amount | decimal | Sim | Valor da cobrança (> 0) |
| email | string | Não | Email do cliente (max 254 chars) |
| mobilePhone | string | Não | Telefone celular |
| description | string | Não | Descrição da cobrança (max 500 chars) |
| externalReference | string | Não | Referência externa para idempotência |
| dueDate | string | Não | Data de vencimento (YYYY-MM-DD). Default: D+1 |

**Response 200:**
```json
{
  "paymentId": "pay_abc123def456",
  "status": "PENDING",
  "customerId": "cus_xyz789",
  "encodedImage": "iVBORw0KGgoAAAANSUhEUgAA...",
  "payload": "00020126580014br.gov.bcb.pix...",
  "expirationDate": "2024-12-31T23:59:59",
  "dueDate": "2024-12-31"
}
```

| Campo | Descrição |
|-------|-----------|
| paymentId | ID da cobrança no Asaas |
| status | Status atual (PENDING, RECEIVED, CONFIRMED, etc.) |
| customerId | ID do cliente criado/encontrado |
| encodedImage | QR Code em Base64 (PNG) |
| payload | Código Pix copia-e-cola |
| expirationDate | Data/hora de expiração do QR Code |
| dueDate | Data de vencimento da cobrança |

**Response 400:** Erro de validação (ver [ERROR_CODES.md](./ERROR_CODES.md))

**Response 502:** Erro na API Asaas

---

#### GET /api/charges/{paymentId}
Consulta o status de uma cobrança.

**Path Parameters:**
| Parâmetro | Tipo | Descrição |
|-----------|------|-----------|
| paymentId | string | ID da cobrança retornado na criação |

**Response 200:**
```json
{
  "id": "pay_abc123def456",
  "status": "RECEIVED",
  "dueDate": "2024-12-31"
}
```

**Status possíveis:**
| Status | Descrição |
|--------|-----------|
| PENDING | Aguardando pagamento |
| RECEIVED | Pagamento recebido (não confirmado) |
| CONFIRMED | Pagamento confirmado |
| OVERDUE | Vencido |
| REFUNDED | Estornado |
| RECEIVED_IN_CASH | Recebido em dinheiro |
| REFUND_REQUESTED | Estorno solicitado |
| CHARGEBACK_REQUESTED | Chargeback solicitado |
| CHARGEBACK_DISPUTE | Chargeback em disputa |
| AWAITING_CHARGEBACK_REVERSAL | Aguardando reversão de chargeback |
| DUNNING_REQUESTED | Negativação solicitada |
| DUNNING_RECEIVED | Negativação recebida |
| AWAITING_RISK_ANALYSIS | Aguardando análise de risco |

---

#### GET /api/charges/list
Lista cobranças paginadas para histórico e dashboard.

**Query Parameters:**
| Parâmetro | Tipo | Obrigatório | Descrição |
|----------|------|-------------|-----------|
| page | int | Não | Página (default: 1) |
| pageSize | int | Não | Itens por página (default: 20, max: 100) |
| status | string | Não | Filtro por status (ex: PENDING, RECEIVED) |
| fromDate | string | Não | Data inicial (YYYY-MM-DD) |
| toDate | string | Não | Data final (YYYY-MM-DD) |

**Response 200:**
```json
{
  "items": [
    {
      "id": "pay_abc123def456",
      "asaasPaymentId": "pay_abc123def456",
      "status": "PENDING",
      "amount": 100.00,
      "dueDate": "2024-12-31",
      "paidAt": null,
      "createdAt": "2024-12-01T12:30:00.0000000Z",
      "subscriberName": "João da Silva"
    }
  ],
  "totalCount": 128,
  "page": 1,
  "pageSize": 20
}
```

---

#### GET /api/charges/stats
Retorna estatísticas agregadas para o dashboard.

**Response 200:**
```json
{
  "totalToday": 12,
  "pendingCount": 5,
  "receivedCount": 7,
  "totalAmountToday": 1520.75,
  "totalAmountReceived": 980.25
}
```

---

### Open Finance (Belvo)

#### POST /api/open-finance/validate-capacity
Valida se a pessoa consultada possui capacidade financeira para o valor declarado.

**Request Body:**
```json
{
  "documentId": "12345678901",
  "claimedAmount": 25000.00,
  "currency": "BRL",
  "linkId": "link_abc123",
  "fromDate": "2024-12-01",
  "toDate": "2024-12-31",
  "reference": "proposta-0001"
}
```

| Campo | Tipo | Obrigatório | Descrição |
|-------|------|-------------|-----------|
| documentId | string | Sim | CPF/CNPJ consultado |
| claimedAmount | decimal | Sim | Valor declarado pelo solicitante |
| currency | string | Não | Moeda (default: BRL) |
| linkId | string | Condicional | ID do link Belvo (obrigatório quando `Belvo:UseMock=false`) |
| fromDate | string | Não | Data inicial (YYYY-MM-DD) |
| toDate | string | Não | Data final (YYYY-MM-DD) |
| reference | string | Não | Referência externa para auditoria |

**Response 200:**
```json
{
  "decision": "APPROVED",
  "isSufficient": true,
  "claimedAmount": 25000.00,
  "availableAmount": 42000.50,
  "currency": "BRL",
  "rationale": "Saldo agregado suficiente para o valor declarado.",
  "source": "belvo",
  "checkedAt": "2026-02-02T19:59:37.000Z",
  "linkId": "link_abc123"
}
```

**Response 400:** Parâmetros inválidos (ex: `documentId` vazio, `claimedAmount` <= 0).
**Response 401:** Token inválido ou ausente.

**Observação:** quando `Belvo:UseMock=true`, o resultado é determinístico e não consulta a API real.

---

### Webhook

#### POST /webhooks/asaas
Recebe notificações de eventos do Asaas.

**Headers:**
| Header | Obrigatório | Descrição |
|--------|-------------|-----------|
| asaas-access-token | Condicional | Token de autenticação (se configurado) |

**Request Body:**
```json
{
  "event": "PAYMENT_CONFIRMED",
  "payment": {
    "id": "pay_abc123def456",
    "status": "CONFIRMED"
  }
}
```

**Eventos suportados:**
| Evento | Descrição |
|--------|-----------|
| PAYMENT_CREATED | Cobrança criada |
| PAYMENT_UPDATED | Cobrança atualizada |
| PAYMENT_CONFIRMED | Pagamento confirmado |
| PAYMENT_RECEIVED | Pagamento recebido |
| PAYMENT_OVERDUE | Cobrança vencida |
| PAYMENT_DELETED | Cobrança excluída |
| PAYMENT_REFUNDED | Pagamento estornado |

**Response 200:**
```json
{
  "received": true
}
```

**Response 401:** Token inválido ou ausente

**Response 400:** Payload inválido

---

## Rate Limiting

| Endpoint | Limite | Janela |
|----------|--------|--------|
| /api/* | 100 requisições | 1 minuto |
| /webhooks/* | 500 requisições | 1 minuto |

Ao exceder o limite, retorna `429 Too Many Requests` com header `Retry-After`.

---

## Exemplos de Uso

### cURL - Autenticação

```bash
curl -X POST http://localhost:5180/auth/token \
  -H "Content-Type: application/json" \
  -d '{
    "clientId": "seu-cliente",
    "clientSecret": "seu-segredo"
  }'
```

### cURL - Criar Cobrança

```bash
curl -X POST http://localhost:5180/api/charges/pix \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer SEU_TOKEN" \
  -d '{
    "name": "João da Silva",
    "cpfCnpj": "12345678901",
    "amount": 100.00,
    "description": "Teste de cobrança"
  }'
```

### cURL - Consultar Cobrança

```bash
curl http://localhost:5180/api/charges/pay_abc123def456 \
  -H "Authorization: Bearer SEU_TOKEN"
```

### cURL - Health Check

```bash
curl http://localhost:5180/health/live
```

---

## SDKs e Integrações

### JavaScript/TypeScript

```typescript
const response = await fetch('http://localhost:5180/api/charges/pix', {
  method: 'POST',
  headers: {
    'Content-Type': 'application/json',
    'Authorization': 'Bearer SEU_TOKEN'
  },
  body: JSON.stringify({
    name: 'João da Silva',
    cpfCnpj: '12345678901',
    amount: 100.00
  })
});

const data = await response.json();
console.log('QR Code:', data.encodedImage);
console.log('Pix Copia-Cola:', data.payload);
```

### C#

```csharp
using var client = new HttpClient();
client.DefaultRequestHeaders.Authorization =
    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", "SEU_TOKEN");
var response = await client.PostAsJsonAsync(
    "http://localhost:5180/api/charges/pix",
    new {
        name = "João da Silva",
        cpfCnpj = "12345678901",
        amount = 100.00m
    });

var result = await response.Content.ReadFromJsonAsync<PixChargeResponse>();
```

---

## Changelog

### v1.0.0
- Criação de cobranças Pix
- Consulta de status
- Webhook para eventos
- Health checks
- Rate limiting
