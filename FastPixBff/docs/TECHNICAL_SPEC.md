# FastPix BFF - Especificacao Tecnica

## Visao geral

O FastPix BFF e uma API em ASP.NET Core que integra com a Asaas para
criacao e consulta de cobrancas Pix. O servico expoe endpoints REST,
protege operacoes sensiveis com JWT e processa webhooks para atualizar
status das cobrancas.

## Arquitetura e componentes

- API: ASP.NET Core Minimal APIs
- Persistencia: SQL Server via Entity Framework Core
- Integracao externa: Asaas API (customers, payments, QR Code)
- Integracao externa: Open Finance (Belvo) para validacao de capacidade financeira
- Resiliencia: retries, timeout e circuit breaker no HttpClient
- Observabilidade: logs estruturados e health checks

## Documentacao viva

- Swagger UI: `/{Docs:RoutePrefix}` (padrao: `/docs`)
- OpenAPI JSON: `/swagger/v1/swagger.json`

## Autenticacao e autorizacao

- Endpoint de autenticacao: `POST /auth/token`
- JWT com HMAC SHA-256
- Claims:
  - `sub`: clientId
  - `name`: nome do cliente
  - `scope`: escopos permitidos
- Policies:
  - `charges:read`
  - `charges:write`

## Endpoints principais

- `GET /`:
  - publico
  - retorna `{ "name": "FastPix" }`

- `POST /auth/token`:
  - publico
  - body:
    - `clientId`
    - `clientSecret`
  - resposta:
    - `accessToken`
    - `tokenType`
    - `expiresIn`

- `POST /api/charges/pix`:
  - autenticado (policy `charges:write`)
  - cria cobranca pix no Asaas e armazena localmente

- `GET /api/charges/{id}`:
  - autenticado (policy `charges:read`)
  - consulta por GUID interno ou `asaasPaymentId`

- `GET /api/charges?externalReference=...`:
  - autenticado (policy `charges:read`)
  - busca por referencia externa

- `GET /api/charges/list`:
  - autenticado (policy `charges:read`)
  - paginação e filtros para histórico

- `GET /api/charges/stats`:
  - autenticado (policy `charges:read`)
  - estatísticas agregadas para dashboard

- `POST /api/open-finance/validate-capacity`:
  - autenticado (policy `charges:read`)
  - valida capacidade financeira via Belvo (mock opcional)

- `POST /webhooks/asaas`:
  - publico (valida token do webhook se configurado)
  - atualiza status das cobrancas

- `GET /health`, `/health/live`, `/health/ready`

## Modelo de dados (resumo)

### ApiClients
- `ClientId` (unique)
- `SecretHash`
- `Scopes`
- `IsActive`
- `CreatedAt`
- `LastAccessAt`

### Subscribers
- dados pessoais minimos + hash de CPF/CNPJ
- LGPD: masking em respostas

### Charges
- `AsaasPaymentId`
- `Status`
- `ExternalReference` (idempotencia)
- `CreatedByClientId`, `OriginIpAddress`

### ChargeStatusHistory
- historico de transicoes de status

## Regras de negocio

- Idempotencia: `externalReference` evita duplicidade
- Atualizacao de status:
  - via webhook Asaas
  - grava historico

## Configuracao

### JWT
- `Jwt:Secret` (min 32 chars)
- `Jwt:Issuer`
- `Jwt:Audience`
- `Jwt:ExpirationMinutes`

### Auth seed
- `Auth:Clients[]` para criar clientes iniciais

### Asaas
- `Asaas:AccessToken`
- `Asaas:BaseUrl`
- `Asaas:UserAgent`
- `Asaas:WebhookToken`
- `Asaas:UseMock`

### Belvo
- `Belvo:BaseUrl`
- `Belvo:SecretId`
- `Belvo:SecretPassword`
- `Belvo:UseMock`

### Docs
- `Docs:Enabled`
- `Docs:RoutePrefix`

### Rate limiting
- `RateLimiting:PermitLimit`
- `RateLimiting:WebhookPermitLimit`

## Resiliencia e timeouts

HttpClient configurado com:
- retry
- circuit breaker
- timeout por tentativa e total

## Observabilidade

- Logs estruturados (informacao, warning, error)
- Health checks para DB e Asaas

## Operacao

### Inicializacao
1) `dotnet run`
2) Servico exposto em `http://localhost:5180`

Para stack completa:
`docker compose up --build` em `infra/dev`.

### Migrations

O app aplica migrations automaticamente no startup.

### Testes

Os testes de contrato sao executados via Newman:
`npm test` em `tests/newman`.
