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
Clientes -> FastPix BFF -> Asaas API
                 |
                 +-> SQL Server
```

### Componentes principais

- **API HTTP:** Minimal APIs no `Program.cs`.
- **Persistencia:** SQL Server via Entity Framework Core.
- **Integracao Asaas:** HttpClient com resiliencia e mock opcional.
- **Integracao Open Finance (Belvo):** HttpClient com autenticacao Basic e mock opcional.
- **Autenticacao:** JWT com politicas por escopo (`charges:read`, `charges:write`).
- **Rate limiting:** limitadores separados para API e webhook.

## Fluxos principais

1. **Autenticacao:** cliente gera token JWT em `POST /auth/token`.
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

- JWT com segredo minimo de 32 caracteres.
- Politicas por escopo para leitura e escrita.
- Webhook com token opcional via header `asaas-access-token`.
- Headers de seguranca HTTP adicionados globalmente.

## Resiliencia e desempenho

- **Retries e timeouts** no HttpClient do Asaas.
- **Circuit breaker** para falhas externas.
- **Response compression** com Brotli/Gzip.
- **Rate limiting** para proteger a API.

## Observabilidade e operacao

- Health checks em `/health`, `/health/live`, `/health/ready`.
- TraceId retornado em erros (Problem Details).
- Logs de eventos de webhook e falhas de integracao.

## Configuracao

Configuracoes principais em `appsettings.json` e variaveis de ambiente:

- `ConnectionStrings__DefaultConnection`
- `Jwt__Secret`, `Jwt__Issuer`, `Jwt__Audience`
- `Asaas__BaseUrl`, `Asaas__AccessToken`, `Asaas__WebhookToken`
- `Belvo__BaseUrl`, `Belvo__SecretId`, `Belvo__SecretPassword`, `Belvo__UseMock`
- `RateLimiting__PermitLimit`, `RateLimiting__WebhookPermitLimit`

## Evolucao do projeto

- Novos endpoints devem seguir o padrao de validacao e Problem Details.
- Testes BDD e colecoes Postman devem acompanhar cada feature.
- Atualizar a matriz de rastreabilidade em `docs/TRACEABILITY.md`.
