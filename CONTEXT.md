# FastPix - Contexto Completo do Projeto

## Visão Geral

FastPix é um sistema completo de geração e gerenciamento de cobranças PIX integrado com a plataforma Asaas. O projeto é composto por:

- **FastPixBff**: API BFF (Backend for Frontend) em ASP.NET Core 10.0
- **fast-pix-nuxt**: Interface administrativa em Nuxt 4 com TypeScript
- **Infraestrutura**: Kong Gateway, Keycloak, SQL Server, Observabilidade (Jaeger, Prometheus, Grafana)
- **Testes**: SpecFlow BDD, Newman/Postman, k6 load tests

## Arquitetura

```
┌─────────────────────────────────────────────────────────┐
│              Cliente (Browser/Mobile)                    │
└───────────────────────┬─────────────────────────────────┘
                        │
                        ▼
┌─────────────────────────────────────────────────────────┐
│         Kong Gateway (:8002)                             │
│  - Rate limiting, CORS, JWT validation                   │
│  - Rotas: /api/*, /webhooks/*, /health                   │
└───────┬──────────────────────┬──────────────────────────┘
        │                      │
        ▼                      ▼
┌──────────────┐      ┌──────────────────────────────────┐
│  Keycloak    │      │   FastPixBff API (:7000)         │
│  (:8081)     │◄─────│   - Endpoints de cobrança        │
│  Identity    │      │   - Webhook Asaas                │
│  Provider    │      │   - Health checks                │
└──────────────┘      │   - Swagger UI (/docs)           │
                      └──────┬─────────┬─────────┬────────┘
                             │         │         │
                             ▼         ▼         ▼
                      ┌──────────┐ ┌────────┐ ┌─────────┐
                      │ SQL      │ │ Asaas  │ │  Belvo  │
                      │ Server   │ │ API    │ │  API    │
                      │ (:1433)  │ │ (Pix)  │ │ (Open   │
                      │          │ │        │ │ Finance)│
                      └──────────┘ └────────┘ └─────────┘
```

### Fluxo de Autenticação

1. Usuário acessa aplicação web ou API
2. Kong valida token JWT (Keycloak ou interno)
3. Token contém scopes: `charges:read`, `charges:write`
4. API valida permissões antes de executar operação

### Fluxo de Criação de Cobrança

1. Cliente envia `POST /api/charges/pix` com dados do pagador
2. API cria/busca subscriber no banco de dados
3. API cria customer na Asaas
4. API cria payment (PIX) na Asaas
5. API busca QR Code do PIX
6. API retorna dados completos (ID, QR Code, payload, links)
7. Webhook da Asaas notifica mudanças de status

## Estrutura de Diretórios

```
fast-pix/
├── FastPixBff/                    # API Backend
│   ├── Auth/                      # Autenticação (JWT, Keycloak, API Key)
│   ├── Data/                      # DbContext e configurações EF Core
│   ├── Entities/                  # Entidades do domínio
│   ├── Models/                    # DTOs e contratos
│   ├── Services/                  # Serviços de negócio
│   ├── Migrations/                # Migrações do banco de dados
│   ├── Program.cs                 # Configuração e endpoints
│   └── docs/                      # Documentação técnica específica
├── FastPixBff.Specs/              # Testes BDD com SpecFlow
│   ├── Features/                  # Arquivos .feature (Gherkin)
│   ├── StepDefinitions/           # Implementação dos steps
│   └── Support/                   # Hooks e configurações
├── fast-pix-nuxt/                 # Frontend administrativo
│   ├── composables/               # Lógica reutilizável
│   │   ├── useAuth.ts             # Autenticação com Keycloak
│   │   └── useFastPixApi.ts       # Cliente da API
│   ├── pages/                     # Rotas automáticas
│   │   ├── index.vue              # Dashboard
│   │   ├── login.vue              # Login
│   │   └── charges/               # Gestão de cobranças
│   ├── stores/                    # Estado global (Pinia)
│   └── middleware/                # Guards de rota
├── infra/                         # Infraestrutura
│   ├── dev/                       # Docker Compose dev
│   └── k8s/                       # Kubernetes manifests
├── docs/                          # Documentação MkDocs
│   ├── index.md                   # Página inicial
│   ├── API.md                     # Referência de endpoints
│   ├── USAGE.md                   # Guia de uso
│   ├── TESTING.md                 # Guia de testes
│   ├── TECHNICAL_SPEC.md          # Especificação técnica
│   ├── TRACEABILITY.md            # Rastreabilidade
│   └── ERROR_CODES.md             # Catálogo de erros
├── tests/                         # Testes de carga e integração
│   ├── load/                      # Scripts k6
│   └── integration/               # Testes de API
├── postman/                       # Coleções Postman
├── scripts/                       # Scripts utilitários
├── Auto Run Docs/                 # Documentação de fases de implementação
├── mkdocs.yml                     # Configuração da documentação
├── Tiltfile                       # Orquestração Tilt
└── CONTEXT.md                     # Este arquivo (contexto para agentes)
```

## Componentes Principais

### 1. FastPixBff API

**Tecnologias:**
- ASP.NET Core 10.0 (Minimal APIs)
- Entity Framework Core 9.0
- SQL Server 2022
- OpenTelemetry (tracing, metrics, logs)

**Principais Classes:**

- `Program.cs`: Configuração da aplicação, middlewares, endpoints
- `ChargeService`: Lógica de negócio para cobranças
- `AsaasService`: Integração com API da Asaas
- `BelvoService`: Integração com API Belvo (Open Finance)
- `FastPixDbContext`: Contexto do banco de dados
- `Subscriber`: Entidade de assinante/cliente
- `Charge`: Entidade de cobrança
- `ApiClient`: Entidade de cliente da API

**Endpoints:**

```
POST   /auth/token                              # Token JWT interno (legado)
POST   /api/charges/pix                         # Criar cobrança PIX
GET    /api/charges/{id}                        # Buscar cobrança por ID
GET    /api/charges/list                        # Listar cobranças (paginado)
GET    /api/charges/stats                       # Estatísticas do dia
POST   /api/open-finance/validate-capacity      # Validar capacidade financeira
POST   /webhooks/asaas                          # Webhook Asaas (público)
GET    /health/live                             # Liveness probe
GET    /health/ready                            # Readiness probe
GET    /docs                                    # Swagger UI
```

**Padrões de Código:**

- Records para DTOs imutáveis
- Injeção de dependência nativa do ASP.NET Core
- Async/await em todas operações de I/O
- XML documentation (`/// <summary>`) em interfaces e classes públicas
- Source Generators para JSON (System.Text.Json)
- ConfigureAwait(false) para evitar deadlocks

### 2. fast-pix-nuxt Frontend

**Tecnologias:**
- Nuxt 4
- TypeScript
- Vue 3 Composition API
- PrimeVue (componentes UI)
- Pinia (state management)
- Keycloak JS (autenticação)

**Principais Composables:**

- `useAuth`: Gerenciamento de autenticação com Keycloak
- `useFastPixApi`: Cliente da API com refresh automático de token

**Páginas:**

- `/`: Dashboard com estatísticas
- `/login`: Login via Keycloak
- `/charges`: Lista de cobranças
- `/charges/create`: Criar nova cobrança
- `/charges/[id]`: Detalhes da cobrança
- `/open-finance/validate`: Validação de capacidade financeira

### 3. Banco de Dados

**Entidades:**

```sql
Subscribers:
  - Id (Guid, PK)
  - Name (string)
  - CpfCnpj (string)
  - Email (string)
  - MobilePhone (string)
  - AsaasCustomerId (string)
  - CreatedAt (DateTime)
  - UpdatedAt (DateTime)
  - LastIpAddress (string)

Charges:
  - Id (Guid, PK)
  - SubscriberId (Guid, FK)
  - AsaasPaymentId (string)
  - Amount (decimal)
  - Status (enum: Pending, Received, Overdue, Cancelled)
  - Description (string)
  - ExternalReference (string)
  - CreatedAt (DateTime)
  - UpdatedAt (DateTime)
  - PaidAt (DateTime?)
  - ClientId (string)
  - IpAddress (string)

ApiClients:
  - Id (Guid, PK)
  - ClientId (string, unique)
  - Name (string)
  - ClientSecretHash (string)
  - Scopes (string, comma-separated)
  - IsActive (bool)
  - CreatedAt (DateTime)
```

### 4. Autenticação e Autorização

**Três mecanismos suportados:**

1. **Keycloak (recomendado para produção):**
   - OpenID Connect
   - Realm: `fastpix`
   - Client: `fastpix-admin`
   - Roles: `charges:read`, `charges:write`

2. **JWT Interno (legado):**
   - Gerado via `POST /auth/token`
   - Configurado em `appsettings.json`
   - Usado para clientes de API

3. **API Key (interno):**
   - Header: `x-consumer-key`
   - Usado para comunicação entre serviços
   - Configurado em Kong

### 5. Observabilidade

**OpenTelemetry:**
- Traces exportados para Jaeger (:16686)
- Metrics exportados para Prometheus (:9090)
- Logs estruturados (JSON)

**Health Checks:**
- `/health/live`: Verifica se a app está respondendo
- `/health/ready`: Verifica se está pronta (DB, Asaas)

**Métricas:**
- Requests por segundo
- Latência (p50, p95, p99)
- Erros (4xx, 5xx)
- Database connection pool

## Testes

### 1. SpecFlow BDD (FastPixBff.Specs)

Testes de comportamento em Gherkin:

```gherkin
Feature: Criar cobrança PIX
  Scenario: Criar cobrança válida
    Given que tenho um cliente autenticado
    When envio uma solicitação de cobrança PIX
    Then a cobrança é criada com sucesso
    And recebo o QR Code do PIX
```

**Executar:**
```bash
dotnet test FastPixBff.Specs
```

### 2. Postman/Newman (tests/postman)

Coleções de testes de API:

- Autenticação
- CRUD de cobranças
- Webhooks
- Validação de erros

**Executar:**
```bash
newman run postman/FastPix.postman_collection.json \
  -e postman/FastPix.env.json
```

### 3. k6 Load Tests (tests/load)

Testes de carga para validar performance:

```javascript
// fastpix.k6.js
export default function() {
  let response = http.post(
    `${BASE_URL}/api/charges/pix`,
    JSON.stringify(payload),
    { headers }
  );
  check(response, {
    'status is 201': (r) => r.status === 201
  });
}
```

**Executar:**
```bash
k6 run tests/load/fastpix.k6.js
```

## Desenvolvimento Local

### Opção 1: Tilt (recomendado)

```bash
tilt up
```

Dashboard: http://localhost:10350

**Serviços disponíveis:**
- API: http://localhost:7000
- Web: http://localhost:3000
- Docs: http://localhost:8000
- Kong: http://localhost:8002
- Keycloak: http://localhost:8081
- Jaeger: http://localhost:16686
- Prometheus: http://localhost:9090
- Grafana: http://localhost:3001

### Opção 2: Docker Compose

```bash
cd infra/dev
docker compose up --build
```

### Opção 3: Dotnet run (apenas API)

```bash
cd FastPixBff
dotnet run
```

API disponível em: http://localhost:5180

## Variáveis de Ambiente

### API (FastPixBff)

```bash
# Asaas
Asaas__AccessToken=SEU_TOKEN
Asaas__WebhookToken=SEU_TOKEN_WEBHOOK
Asaas__BaseUrl=https://sandbox.asaas.com/api/v3

# Keycloak
Keycloak__Authority=http://keycloak:8080/realms/fastpix
Keycloak__Audience=fastpix-api
Keycloak__RequireHttpsMetadata=false

# JWT Interno
Jwt__Secret=SUA_CHAVE_SUPER_SECRETA_COM_32_CHARS
Jwt__Issuer=FastPixBff
Jwt__Audience=FastPixBff.Clients
Jwt__ExpirationMinutes=60

# API Key
ApiKey__HeaderName=x-consumer-key
ApiKey__InternalKey=fastpix-internal-key

# Database
ConnectionStrings__DefaultConnection=Server=localhost,1433;Database=FastPixDb;...

# Belvo (Open Finance)
Belvo__UseMock=false
Belvo__BaseUrl=https://api.belvo.com
Belvo__SecretId=SEU_SECRET_ID
Belvo__SecretPassword=SEU_SECRET_PASSWORD
```

### Web (fast-pix-nuxt)

```bash
NUXT_PUBLIC_API_BASE_URL=http://localhost:8002
NUXT_PUBLIC_KEYCLOAK_URL=http://localhost:8081
NUXT_PUBLIC_KEYCLOAK_REALM=fastpix
NUXT_PUBLIC_KEYCLOAK_CLIENT_ID=fastpix-admin
```

## Padrões de Documentação

### C# (XML Documentation)

```csharp
/// <summary>
/// Cria uma nova cobrança PIX no sistema.
/// </summary>
/// <param name="request">Dados da cobrança.</param>
/// <param name="clientId">ID do cliente que está criando a cobrança.</param>
/// <param name="ipAddress">Endereço IP de origem.</param>
/// <param name="ct">Token de cancelamento.</param>
/// <returns>A cobrança criada.</returns>
/// <exception cref="AsaasException">Quando ocorre erro na API da Asaas.</exception>
public async Task<Charge> CreateChargeAsync(
    PixChargeRequest request,
    string? clientId,
    string? ipAddress,
    CancellationToken ct = default)
{
    // ...
}
```

### TypeScript (JSDoc)

```typescript
/**
 * Composable para autenticação com Keycloak.
 * 
 * @returns {Object} Métodos e estado de autenticação
 * @property {Function} login - Redireciona para login do Keycloak
 * @property {Function} logout - Faz logout e limpa sessão
 * @property {Function} checkAuth - Verifica se usuário está autenticado
 * @property {ComputedRef<boolean>} isAuthenticated - Se está autenticado
 * @property {ComputedRef<string>} token - Token JWT atual
 * 
 * @example
 * const { login, isAuthenticated } = useAuth()
 * if (!isAuthenticated.value) {
 *   await login()
 * }
 */
export const useAuth = () => {
  // ...
}
```

### Markdown

- Usar títulos hierárquicos (# ## ### ####)
- Incluir exemplos de código com syntax highlighting
- Usar tabelas para dados estruturados
- Incluir diagramas quando apropriado (Mermaid, ASCII art)
- Links relativos para navegação entre documentos

## Convenções de Código

### C#
- PascalCase para classes, métodos, propriedades
- camelCase para parâmetros, variáveis locais
- Prefixo `_` para campos privados
- Prefixo `I` para interfaces
- Usar `sealed` quando classe não deve ser herdada
- Preferir `record` para DTOs imutáveis
- Usar `CancellationToken` em métodos async

### TypeScript
- PascalCase para tipos, interfaces, componentes
- camelCase para variáveis, funções, métodos
- Preferir `const` sobre `let`
- Usar Composition API (Vue 3)
- Exportar tipos separadamente de valores

### SQL
- PascalCase para nomes de tabelas e colunas
- Singular para nomes de tabelas (Charge, não Charges)
- Usar GUID para primary keys
- Incluir CreatedAt, UpdatedAt em todas tabelas
- Índices em foreign keys e campos de busca

## Roadmap e Melhorias Futuras

- [ ] Implementar cache Redis para performance
- [ ] Adicionar suporte a múltiplos gateways de pagamento
- [ ] Implementar notificações em tempo real (SignalR)
- [ ] Dashboard de analytics avançado
- [ ] Aplicativo mobile (React Native)
- [ ] Suporte a internacionalização (i18n)
- [ ] Migração para Azure/AWS
- [ ] Implementar Event Sourcing

## Links Úteis

- **Documentação oficial:** http://localhost:8000 (mkdocs serve)
- **Swagger UI:** http://localhost:7000/docs
- **Repositório:** https://github.com/ktfth/fast-pix
- **Asaas API Docs:** https://docs.asaas.com
- **Belvo API Docs:** https://docs.belvo.com

## Contribuindo

1. Clone o repositório
2. Crie uma branch: `git checkout -b feature/minha-feature`
3. Siga os padrões de código e documentação
4. Execute os testes: `dotnet test && npm test`
5. Commit suas mudanças
6. Abra um Pull Request

## Licença

[Definir licença do projeto]

---

**Nota para Agentes de IA/Código:**

Este documento serve como contexto completo do projeto FastPix. Use-o para:
- Entender a arquitetura e componentes
- Localizar arquivos e funcionalidades
- Seguir padrões de código e documentação
- Tomar decisões consistentes com o design existente

Sempre consulte a documentação específica em `/docs` para detalhes sobre APIs, testes e especificações técnicas.
