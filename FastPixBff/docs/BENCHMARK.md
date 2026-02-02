# FastPix BFF - Benchmark e Teste de Carga

Este documento descreve um benchmark simples e um teste de carga com k6.

## Pre-requisitos

- API rodando em `http://localhost:5180`
- k6 instalado (https://k6.io)
- Credenciais validas:
  - `clientId`
  - `clientSecret`

## Benchmark rapido (endpoint raiz)

Objetivo: medir latencia e throughput do endpoint `/`.

Exemplo com k6 (1 usuario, 1 minuto):

```
k6 run -e BASE_URL=http://localhost:5180 -e CLIENT_ID=dev-client -e CLIENT_SECRET=dev-client-secret tests/load/fastpix.k6.js
```

Se o endpoint de autenticacao exigir token, passe um token valido:

```
k6 run -e BASE_URL=http://localhost:5180 -e ACCESS_TOKEN=SEU_TOKEN tests/load/fastpix.k6.js
```

## Teste de carga

Objetivo: gerar carga em `/api/charges/pix` e `/api/charges/{id}`.

Parametros:
- `VUS`: usuarios virtuais
- `DURATION`: duracao do teste

Exemplo:

```
k6 run -e BASE_URL=http://localhost:5180 -e CLIENT_ID=dev-client -e CLIENT_SECRET=dev-client-secret -e VUS=20 -e DURATION=2m tests/load/fastpix.k6.js
```

## Benchmark automatizado (CPU/Mem/Disco/Rede)

Execute o script PowerShell para rodar o k6 e coletar metricas:

```
pwsh .\tests\load\run_benchmark.ps1 -BaseUrl "http://localhost:5180" -Vus 5 -Duration "30s" -ClientId "dev-client" -ClientSecret "dev-client-secret"
```

Se o /auth/token estiver protegido:

```
pwsh .\tests\load\run_benchmark.ps1 -BaseUrl "http://localhost:5180" -Vus 5 -Duration "30s" -AccessToken "SEU_TOKEN"
```

Os resultados sao gravados em `tests/load/results/`:

- `k6-<timestamp>.txt`
- `perf-<timestamp>.csv`

## O que observar

- p95 de resposta
- taxa de erro (HTTP >= 400)
- throughput (req/s)
- consumo de CPU/memoria
