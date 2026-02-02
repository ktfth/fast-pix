# Rastreabilidade

Este documento define como manter a rastreabilidade ponta-a-ponta entre requisitos, implementacao, testes e evidencias.

## Objetivo

Garantir que cada funcionalidade tenha:
- descricao funcional clara,
- referencia ao(s) endpoint(s) e componentes,
- testes automatizados associados,
- evidencia para auditoria (logs, traceId, relatorios).

## Matriz de rastreabilidade (modelo)

Preencha/atualize esta tabela sempre que houver mudancas relevantes.

| Requisito / Funcionalidade | Endpoints / Componentes | Testes automatizados | Evidencia / Logs |
|---|---|---|---|
| Criar cobranca Pix | `POST /api/charges/pix` | SpecFlow: `FastPixBff.Specs/Features/`; Newman: `tests/newman/` | traceId quando presente; logs de integracao Asaas |
| Consultar cobranca | `GET /api/charges/{paymentId}` | SpecFlow: `FastPixBff.Specs/Features/`; Newman: `tests/newman/` | traceId quando presente; logs de consulta |
| Historico de cobrancas | `GET /api/charges/list` | Newman: `tests/newman/` | traceId quando presente; logs de listagem |
| Estatisticas do dashboard | `GET /api/charges/stats` | Newman: `tests/newman/` | traceId quando presente; logs de agregacao |
| Open Finance - capacidade financeira | `POST /api/open-finance/validate-capacity` | Newman: `tests/newman/` | traceId quando presente; logs de consulta Belvo |
| Webhook Asaas | `POST /webhooks/asaas` | SpecFlow: `FastPixBff.Specs/Features/`; Newman: `tests/newman/` | traceId quando presente; logs de eventos |
| Health checks | `/health/live`, `/health/ready`, `/health` | Newman: `tests/newman/` | logs de health; metricas de disponibilidade |

## Artefatos de suporte

- **Docs:** `docs/` (API, erros, testes e uso).
- **Testes BDD:** `FastPixBff.Specs/`.
- **Colecao Postman:** `postman/FastPix-BFF.postman_collection.json`.
- **Execucao Newman:** `tests/newman/`.

## Evidencias recomendadas

- Relatorios de testes (Newman e SpecFlow).
- Logs de integracao com Asaas.
- Headers de rastreio quando presentes (`X-Trace-Id`).
- Versionamento de configuracao (ex.: `appsettings*.json`).

## Procedimento de atualizacao

1. Atualize a documentacao funcional (API/USAGE).
2. Ajuste ou crie testes para o novo comportamento.
3. Atualize a matriz acima.
4. Registre evidencia de execucao (relatorios/logs).
