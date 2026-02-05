# Infra - FastPix BFF

## Dev (Tilt - recomendado)

O ambiente de desenvolvimento usa **Tilt** como orquestrador sobre Docker Compose.
O Tilt oferece dashboard visual, controle de dependencias entre servicos e trigger manual de testes.

```bash
# Na raiz do projeto
tilt up
```

Dashboard: http://localhost:10350

| Servico    | URL                          | Label          |
|------------|------------------------------|----------------|
| Kong       | http://localhost:8000         | infra          |
| Keycloak   | http://localhost:8081         | infra          |
| API        | http://localhost:7000/docs    | backend        |
| Web        | http://localhost:3000         | frontend       |
| Docs       | http://localhost:8000         | docs           |
| DB         | localhost:1433               | infra          |
| Jaeger     | http://localhost:16686        | observability  |
| Prometheus | http://localhost:9090         | observability  |
| Grafana    | http://localhost:3001         | observability  |
| Newman     | (trigger manual no dashboard)| tests          |
| Specs      | (trigger manual no dashboard)| tests          |
| Load test  | (trigger manual no dashboard)| tests          |

Para derrubar:
```bash
tilt down
```

### Dev (Docker Compose direto)

Alternativa sem Tilt:

```bash
cd infra/dev
docker compose up --build
```

Kong: http://localhost:${KONG_PROXY_PORT}
Keycloak: http://localhost:${KEYCLOAK_PORT}
API: http://localhost:${APP_PORT}
Docs: http://localhost:${DOCS_PORT}
Web (Nuxt): http://localhost:${WEB_PORT}

### Hot reload no container (dev)

O compose do dev usa override com `dotnet watch` e volume do codigo.
O Tilt carrega ambos os compose files automaticamente, entao hot reload funciona sem configuracao extra.

Se estiver no Windows, o watcher funciona melhor com polling:

```
DOTNET_USE_POLLING_FILE_WATCHER=1
```

Para rodar testes em containers (sem Tilt):
```bash
docker compose --profile tests up --build --abort-on-container-exit
```

## Canary

```bash
cd infra/canary
docker compose up --build
```

Kong: http://localhost:${KONG_PROXY_PORT}
Keycloak: http://localhost:${KEYCLOAK_PORT}
API: http://localhost:${APP_PORT}
Docs: http://localhost:${DOCS_PORT}
Web (Nuxt): http://localhost:${WEB_PORT}

## Variaveis

Edite os arquivos `.env` em cada ambiente para ajustar tokens, segredos e portas:

- `APP_PORT`: porta da API BFF
- `DOCS_PORT`: porta da documentacao
- `WEB_PORT`: porta da interface Nuxt
- `KONG_PROXY_PORT`: porta do proxy do Kong
- `KONG_ADMIN_PORT`: porta admin do Kong
- `KEYCLOAK_PORT`: porta do Keycloak
- `KEYCLOAK_REALM`: realm do Keycloak
- `KEYCLOAK_CLIENT_ID`: client id do app
- `KONG_INTERNAL_API_KEY`: chave de consumo interna
- `BELVO_USE_MOCK`: true para mock Open Finance
- `BELVO_BASE_URL`: base URL da Belvo
- `BELVO_SECRET_ID`: credencial da Belvo
- `BELVO_SECRET_PASSWORD`: credencial da Belvo

Obs: a chave interna tambem esta declarada no `kong.yml` de cada ambiente.

## Kong

Rotas expostas para uso externo:

- `/api` (endpoints da API)
- `/webhooks` (Asaas)
- `/health`, `/health/live`, `/health/ready`

Rotas internas:

- `/internal/*` (acesso completo, exige `x-consumer-key`)

## Keycloak (dev)

Usuario: `fastpix-admin`  
Senha: `fastpix`
