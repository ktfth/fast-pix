# Especificacao Tecnica

## Visao geral

O FastPix BFF e uma API em ASP.NET Core que centraliza a criacao e consulta de cobrancas Pix usando a plataforma Asaas. O objetivo e fornecer um backend simples para frontends (web, mobile, checkout) com validacoes, padronizacao de erros e rastreabilidade.

## Principios de projeto

- **BFF (Backend for Frontend):** expor contratos simples, concentrar integracoes externas e reduzir complexidade no cliente.
- **Seguranca por padrao:** JWT com escopos, validacao de payload, headers de seguranca e rate limiting.
- **Observabilidade:** logs estruturados, health checks e traceId para suporte.
- **Resiliencia:** retries, timeouts e circuit breaker para chamadas externas.

## Arquitetura

```
                        ┌─────────────────────────────────────────────┐
                        │             Tilt (orquestrador)             │
                        │         http://localhost:10350              │
                        └──┬───────┬───────┬───────┬───────┬─────┬───┘
                           │       │       │       │       │     │
           ┌─────────────┐  ┌────────┐  ┌────────┐  ┌──────┐  ┌────┐  ┌────────┐
           │ SQL Server  │  │  Kong  │  │Web Nuxt│  │Docs  │  │Test│  │Observ. │
           │ :1433       │  │:8002   │  │:3000   │  │:8000 │  │man.│  │Jaeger  │
           └─────────────┘  └──┬─────┘  └────────┘  └──────┘  └────┘  │:16686 │
                               │                                    │Prom.  │
                               ├──► API (:7000)                     │:9090  │
                               ├──► Keycloak (:8081)                │Grafana│
                               ├──► Asaas API                       │:3001  │
                               ├──► Belvo API                       └────────┘
                               └──► SQL Server
```

### Infraestrutura local

O ambiente de desenvolvimento usa **Tilt** como orquestrador sobre Docker Compose.
O Tilt oferece dashboard visual, controle de dependencias e trigger manual de testes.

| Servico    | Porta | Label          | Descricao                          |
|------------|-------|----------------|------------------------------------|
| db         | 1433  | infra          | SQL Server 2022                    |
| kong       | 8002  | infra          | API Gateway (rotas externas/internas) |
| keycloak   | 8081  | infra          | Identity Provider (SSO)            |
| api        | 7000  | backend        | ASP.NET Core 10.0 com hot reload   |
| web        | 3000  | frontend       | Nuxt 4 dev server                  |
| docs       | 8000  | docs           | MkDocs com Material theme          |
| jaeger     | 16686 | observability  | Distributed tracing (OTLP :4317)   |
| prometheus | 9090  | observability  | Metricas e alertas                 |
| grafana    | 3001  | observability  | Dashboards (Prometheus + Jaeger)   |
| newman     | -     | tests          | Testes API (trigger manual)        |
| specs      | -     | tests          | Testes BDD SpecFlow (trigger manual)|
| load-test  | -     | tests          | k6 via PowerShell (trigger manual) |

Iniciar o ambiente:

```bash
tilt up
```

Dashboard: `http://localhost:10350`

Derrubar tudo:

```bash
tilt down
```

### Componentes principais

- **API HTTP:** Minimal APIs no `Program.cs`.
- **Persistencia:** SQL Server via Entity Framework Core.
- **Integracao Asaas:** HttpClient com resiliencia e mock opcional.
- **Integracao Open Finance (Belvo):** HttpClient com autenticacao Basic e mock opcional.
- **Autenticacao:** Keycloak (OIDC) + API Key interna; JWT legado ainda disponivel.
- **Rate limiting:** limitadores separados para API e webhook.

## Fluxos principais

1. **Autenticacao:** app redireciona para Keycloak e recebe token OIDC.
2. **Criacao de cobranca:** `POST /api/charges/pix` cria cobranca e retorna QR Code/payload.
3. **Consulta:** `GET /api/charges/{id}` retorna status e dados da cobranca.
4. **Historico:** `GET /api/charges/list` lista cobrancas com paginacao e filtros.
5. **Dashboard:** `GET /api/charges/stats` entrega metricas agregadas.
6. **Open Finance:** `POST /api/open-finance/validate-capacity` valida capacidade financeira via Belvo.
7. **Webhook:** `POST /webhooks/asaas` recebe eventos e atualiza status local.

## Dados e entidades (alto nivel)

- **ApiClients:** clientes autenticados e escopos permitidos.
- **Charges:** cobrancas com status, valor e vinculo com subscriber.
- **Subscribers:** dados do pagador (com mascaramento de PII nas respostas).

## Seguranca

- Keycloak como provedor de identidade (SSO).
- API Key interna validada no Kong (header `x-consumer-key`).
- JWT legado com segredo minimo de 32 caracteres (uso interno/compatibilidade).
- Politicas por escopo/roles para leitura e escrita.
- Webhook com token opcional via header `asaas-access-token`.
- Headers de seguranca HTTP adicionados globalmente.

## Resiliencia e desempenho

- **Retries e timeouts** no HttpClient do Asaas.
- **Circuit breaker** para falhas externas.
- **Response compression** com Brotli/Gzip.
- **Rate limiting** para proteger a API.

## Observabilidade e operacao

- **OpenTelemetry:** traces, metricas e logs exportados via OTLP para Jaeger.
- **Prometheus:** metricas expostas em `/metrics`, coletadas a cada 15s.
- **Grafana:** dashboards com datasources Prometheus e Jaeger pre-configurados.
- Health checks em `/health`, `/health/live`, `/health/ready`.
- TraceId retornado em erros (Problem Details).
- Logs de eventos de webhook e falhas de integracao.

## Configuracao

Configuracoes principais em `appsettings.json` e variaveis de ambiente:

- `ConnectionStrings__DefaultConnection`
- `Jwt__Secret`, `Jwt__Issuer`, `Jwt__Audience`
- `Keycloak__Authority`, `Keycloak__Audience`, `Keycloak__RequireHttpsMetadata`
- `ApiKey__HeaderName`, `ApiKey__InternalKey`
- `Asaas__BaseUrl`, `Asaas__AccessToken`, `Asaas__WebhookToken`
- `Belvo__BaseUrl`, `Belvo__SecretId`, `Belvo__SecretPassword`, `Belvo__UseMock`
- `RateLimiting__PermitLimit`, `RateLimiting__WebhookPermitLimit`

## Evolucao do projeto

- Novos endpoints devem seguir o padrao de validacao e Problem Details.
- Testes BDD e colecoes Postman devem acompanhar cada feature.
- Atualizar a matriz de rastreabilidade em `docs/TRACEABILITY.md`.
