# FastPix BFF

Documentacao oficial da API BFF para geracao de cobrancas Pix via Asaas.

## Inicio rapido

1. Instale dependencias da documentacao:
   ```bash
   pip install -r requirements-docs.txt
   ```
2. Suba a documentacao localmente:
   ```bash
   mkdocs serve
   ```
3. Acesse: `http://localhost:8000`

## Executar a API localmente

```bash
dotnet run --project FastPixBff
```

Base URL local: `http://localhost:5180`

## Executar stack completa (API + Docs + Web)

```bash
cd infra/dev
docker compose up --build
```

URLs:
- API: `http://localhost:${APP_PORT}`
- Docs: `http://localhost:${DOCS_PORT}`
- Web (Nuxt Admin): `http://localhost:${WEB_PORT}`

## Como navegar

- **Uso da Aplicacao:** fluxo de uso, ambientes e exemplos rapidos.
- **API:** referencia completa de endpoints, payloads e exemplos.
- **Codigos de Erro:** catalogo de erros e padrao RFC 7807.
- **Testes:** como executar SpecFlow, Postman/Newman e k6.
- **Especificacao Tecnica:** arquitetura e decisoes de projeto.
- **Rastreabilidade:** matriz e artefatos para auditoria ponta-a-ponta.
- **Open Finance:** validacao de capacidade financeira via Belvo.
