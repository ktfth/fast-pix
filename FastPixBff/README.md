# FastPixBff

BFF em ASP.NET Core para cobrancas Pix rapidas usando a API da Asaas.

## Configuracao

Preencha o token de API no `appsettings.json` ou via variavel de ambiente:

```
setx Asaas__AccessToken "SEU_TOKEN"
```

Para validar webhooks, configure tambem o token do webhook:

```
setx Asaas__WebhookToken "SEU_TOKEN_WEBHOOK"
```

## Autenticacao

### Keycloak (recomendado)

Configure a autoridade e audience do Keycloak:

```
setx Keycloak__Authority "http://keycloak:8080/realms/fastpix"
setx Keycloak__Audience ""  # opcional (audience)
setx Keycloak__RequireHttpsMetadata "false"
```

Os escopos/roles esperados sao `charges:read` e `charges:write` (ou `charges:*`).

### Chave de consumo interna (API Key)

Para uso interno via Kong:

```
setx ApiKey__HeaderName "x-consumer-key"
setx ApiKey__InternalKey "fastpix-internal-key"
```

### JWT interno (legado)

Se precisar emitir token pela API (`/auth/token`):

```
setx Jwt__Secret "SUA_CHAVE_SUPER_SECRETA_COM_32_CHARS"
setx Jwt__Issuer "FastPixBff"
setx Jwt__Audience "FastPixBff.Clients"
setx Jwt__ExpirationMinutes "60"
```

Cadastre ao menos um cliente de API via configuracao:

```
setx Auth__Clients__0__ClientId "seu-cliente"
setx Auth__Clients__0__Name "Cliente Principal"
setx Auth__Clients__0__ClientSecret "seu-segredo"
setx Auth__Clients__0__Scopes "charges:read,charges:write"
```

## Endpoints

- `POST /auth/token` (interno/legado)
- `POST /api/charges/pix`
- `GET /api/charges/{paymentId}`
- `GET /api/charges/list`
- `GET /api/charges/stats`
- `POST /api/open-finance/validate-capacity`
- `POST /webhooks/asaas`
- `GET /health`
- Swagger UI: `GET /docs`

## Kong (gateway)

- Externo: `/api`, `/webhooks`, `/health`
- Interno: `/internal/*` (exige `x-consumer-key`)

## Exemplo de cobranca Pix

```
curl -X POST http://localhost:8002/api/charges/pix ^
  -H "Content-Type: application/json" ^
  -H "Authorization: Bearer SEU_TOKEN" ^
  -d "{\"name\":\"Maria Silva\",\"cpfCnpj\":\"12345678900\",\"email\":\"maria@email.com\",\"mobilePhone\":\"11999999999\",\"amount\":25.90,\"description\":\"Pedido 123\"}"
```

## Postman

A colecao Postman inclui um request de autenticacao que gera o token e salva em `accessToken`.
Antes de executar, preencha no ambiente:

- `clientId`
- `clientSecret`
- `baseUrl`

Depois rode a pasta `Charges` ou o `Fluxo Completo`. As chamadas protegidas usam
`Authorization: Bearer {{accessToken}}` automaticamente.

## Swagger (JWT)

No `/docs`, use o campo de token no topo (Bearer) para testar rotas autenticadas.

## Especificacao tecnica

Consulte `docs/TECHNICAL_SPEC.md`.

## Open Finance (Belvo)

Para usar o provedor real, configure:

```
setx Belvo__UseMock "false"
setx Belvo__BaseUrl "https://api.belvo.com"
setx Belvo__SecretId "SEU_SECRET_ID"
setx Belvo__SecretPassword "SEU_SECRET_PASSWORD"
```

## Benchmark e carga

Consulte `docs/BENCHMARK.md`. O script de carga esta em `tests/load/fastpix.k6.js`.
