# Infra - FastPix BFF

## Dev

```bash
cd infra/dev
docker compose up --build
```

API: http://localhost:${APP_PORT}
Docs: http://localhost:${DOCS_PORT}
Web (Nuxt): http://localhost:${WEB_PORT}

### Hot reload no container (dev)

O compose do dev usa override com `dotnet watch` e volume do codigo.

```bash
cd infra/dev
docker compose up --build
```

Se estiver no Windows, o watcher funciona melhor com polling:

```
DOTNET_USE_POLLING_FILE_WATCHER=1
```

Para rodar testes em containers:
```bash
docker compose --profile tests up --build --abort-on-container-exit
```

## Canary

```bash
cd infra/canary
docker compose up --build
```

API: http://localhost:${APP_PORT}
Docs: http://localhost:${DOCS_PORT}
Web (Nuxt): http://localhost:${WEB_PORT}

## Variaveis

Edite os arquivos `.env` em cada ambiente para ajustar tokens, segredos e portas:

- `APP_PORT`: porta da API BFF
- `DOCS_PORT`: porta da documentacao
- `WEB_PORT`: porta da interface Nuxt
- `BELVO_USE_MOCK`: true para mock Open Finance
- `BELVO_BASE_URL`: base URL da Belvo
- `BELVO_SECRET_ID`: credencial da Belvo
- `BELVO_SECRET_PASSWORD`: credencial da Belvo
