# Uso da Aplicacao

## Fluxo principal

1. Autenticar em `POST /auth/token` e obter o JWT.
2. Criar uma cobranca Pix em `/api/charges/pix`.
3. Entregar o QR Code (Base64) ou o payload copia-e-cola para o pagador.
4. Consultar status em `/api/charges/{paymentId}` ou receber eventos via webhook.
5. Usar `/api/charges/list` e `/api/charges/stats` para dashboard e historico.
6. (Opcional) Validar capacidade financeira via Open Finance em `/api/open-finance/validate-capacity`.

## Ambientes

- Producao: `https://api.fastpix.com`
- Sandbox: `https://sandbox.fastpix.com`
- Local (dotnet run): `http://localhost:5180`
- Local (docker compose): `http://localhost:${APP_PORT}`

## Exemplo rapido (cURL)

### Criar cobranca
```bash
curl -X POST http://localhost:5180/api/charges/pix \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer SEU_TOKEN" \
  -d '{
    "name": "Joao da Silva",
    "cpfCnpj": "12345678901",
    "amount": 100.00,
    "description": "Teste de cobranca"
  }'
```

### Consultar cobranca
```bash
curl http://localhost:5180/api/charges/pay_abc123def456 \
  -H "Authorization: Bearer SEU_TOKEN"
```

### Listar cobrancas
```bash
curl "http://localhost:5180/api/charges/list?page=1&pageSize=20" \
  -H "Authorization: Bearer SEU_TOKEN"
```

### Estatisticas
```bash
curl http://localhost:5180/api/charges/stats \
  -H "Authorization: Bearer SEU_TOKEN"
```

### Validar capacidade financeira (Open Finance)
```bash
curl -X POST http://localhost:5180/api/open-finance/validate-capacity \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer SEU_TOKEN" \
  -d '{
    "documentId": "12345678901",
    "claimedAmount": 25000.00,
    "currency": "BRL",
    "linkId": "link_abc123"
  }'
```

## Webhook (Asaas)

- Endpoint: `POST /webhooks/asaas`
- Header opcional: `asaas-access-token`
- Eventos suportados: `PAYMENT_CREATED`, `PAYMENT_CONFIRMED`, `PAYMENT_RECEIVED`.

## Boas praticas

- Use `externalReference` para idempotencia.
- Sempre capture `traceId` quando presente para suporte.
- Respeite `Retry-After` ao receber 429.

Para detalhes completos, consulte a pagina **API**.
