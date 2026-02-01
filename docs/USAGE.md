# Uso da Aplicacao

## Fluxo principal

1. Criar uma cobranca Pix em `/api/charges/pix`.
2. Entregar o QR Code (Base64) ou o payload copia-e-cola para o pagador.
3. Consultar status em `/api/charges/{paymentId}` ou receber eventos via webhook.

## Ambientes

- Producao: `https://api.fastpix.com`
- Sandbox: `https://sandbox.fastpix.com`
- Local: `http://localhost:5177`

## Exemplo rapido (cURL)

### Criar cobranca
```bash
curl -X POST http://localhost:5177/api/charges/pix \
  -H "Content-Type: application/json" \
  -d '{
    "name": "Joao da Silva",
    "cpfCnpj": "12345678901",
    "amount": 100.00,
    "description": "Teste de cobranca"
  }'
```

### Consultar cobranca
```bash
curl http://localhost:5177/api/charges/pay_abc123def456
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
