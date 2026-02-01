# Catálogo de Erros - FastPix BFF API

## Padrão de Resposta de Erro (RFC 7807)

Todos os erros seguem o padrão [RFC 7807 Problem Details](https://tools.ietf.org/html/rfc7807):

```json
{
  "type": "https://fastpix.com/errors/{error-type}",
  "title": "Título do erro",
  "status": 400,
  "detail": "Descrição detalhada do erro",
  "instance": "/api/charges/pix",
  "traceId": "00-abc123-def456-00"
}
```

---

## Erros de Validação (400 Bad Request)

### VAL001 - Nome obrigatório
```json
{
  "type": "https://tools.ietf.org/html/rfc7231#section-6.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "name": ["Nome do cliente e obrigatorio."]
  }
}
```
**Causa:** Campo `name` não enviado ou vazio.
**Solução:** Envie o nome do cliente com 1-200 caracteres.

---

### VAL002 - Nome excede limite
```json
{
  "errors": {
    "name": ["Nome deve ter no maximo 200 caracteres."]
  }
}
```
**Causa:** Campo `name` com mais de 200 caracteres.
**Solução:** Reduza o nome para no máximo 200 caracteres.

---

### VAL003 - CPF/CNPJ obrigatório
```json
{
  "errors": {
    "cpfCnpj": ["CPF/CNPJ e obrigatorio."]
  }
}
```
**Causa:** Campo `cpfCnpj` não enviado ou vazio.
**Solução:** Envie um CPF (11 dígitos) ou CNPJ (14 dígitos).

---

### VAL004 - CPF/CNPJ inválido
```json
{
  "errors": {
    "cpfCnpj": ["CPF/CNPJ invalido."]
  }
}
```
**Causa:** CPF/CNPJ com quantidade de dígitos incorreta.
**Solução:** CPF deve ter 11 dígitos, CNPJ deve ter 14 dígitos.

---

### VAL005 - Valor inválido
```json
{
  "errors": {
    "amount": ["Valor deve ser maior que zero."]
  }
}
```
**Causa:** Campo `amount` é zero ou negativo.
**Solução:** Envie um valor maior que 0.

---

### VAL006 - Valor excede limite
```json
{
  "errors": {
    "amount": ["Valor excede o limite permitido."]
  }
}
```
**Causa:** Campo `amount` maior que R$ 999.999.999,99.
**Solução:** Reduza o valor da cobrança.

---

### VAL007 - Email inválido
```json
{
  "errors": {
    "email": ["Email deve ter no maximo 254 caracteres."]
  }
}
```
**Causa:** Email com mais de 254 caracteres.
**Solução:** Use um email válido com até 254 caracteres.

---

### VAL008 - Descrição inválida
```json
{
  "errors": {
    "description": ["Descricao deve ter no maximo 500 caracteres."]
  }
}
```
**Causa:** Descrição com mais de 500 caracteres.
**Solução:** Reduza a descrição para até 500 caracteres.

---

## Erros de Autenticação (401 Unauthorized)

### AUTH001 - Token de webhook ausente
```http
HTTP/1.1 401 Unauthorized
```
**Causa:** Webhook recebido sem header `asaas-access-token`.
**Solução:** Configure o token de webhook no Asaas.

---

### AUTH002 - Token de webhook inválido
```http
HTTP/1.1 401 Unauthorized
```
**Causa:** Token enviado não corresponde ao configurado.
**Solução:** Verifique o token configurado em `Asaas:WebhookToken`.

---

## Erros de Rate Limiting (429 Too Many Requests)

### RATE001 - Limite de requisições excedido
```http
HTTP/1.1 429 Too Many Requests
Retry-After: 60
```
**Causa:** Excedeu o limite de requisições por minuto.
**Limites:**
- API: 100 req/min
- Webhook: 500 req/min

**Solução:** Aguarde o tempo indicado no header `Retry-After`.

---

## Erros de Integração (502/503/504)

### INT001 - Erro na API Asaas
```json
{
  "type": "https://tools.ietf.org/html/rfc7231#section-6.6.2",
  "title": "Erro ao criar cobranca Pix",
  "status": 502,
  "detail": "Mensagem de erro da API Asaas",
  "traceId": "00-abc123-def456-00"
}
```
**Causa:** A API do Asaas retornou erro.
**Solução:** Verifique os dados enviados e tente novamente.

---

### INT002 - Serviço indisponível
```json
{
  "type": "https://tools.ietf.org/html/rfc7231#section-6.6.4",
  "title": "Servico temporariamente indisponivel",
  "status": 503,
  "traceId": "00-abc123-def456-00"
}
```
**Causa:** API Asaas ou banco de dados indisponível.
**Solução:** Tente novamente em alguns minutos.

---

## Erros Internos (500 Internal Server Error)

### ERR001 - Erro interno
```json
{
  "type": "https://tools.ietf.org/html/rfc7231#section-6.6.1",
  "title": "Erro interno do servidor",
  "status": 500,
  "traceId": "00-abc123-def456-00"
}
```
**Causa:** Erro não esperado no servidor.
**Solução:** Entre em contato com o suporte informando o `traceId`.

---

## Headers de Resposta Importantes

| Header | Descrição |
|--------|-----------|
| `X-Trace-Id` | ID único para rastreamento (usar em suporte) |
| `Retry-After` | Tempo em segundos para retry (em 429) |
| `X-RateLimit-Limit` | Limite de requisições |
| `X-RateLimit-Remaining` | Requisições restantes |

---

## Boas Práticas

1. **Sempre capture o `traceId`** para facilitar debug
2. **Implemente retry com backoff** para erros 5xx
3. **Respeite o `Retry-After`** em respostas 429
4. **Valide dados no cliente** antes de enviar
5. **Use idempotência** com `externalReference` para evitar duplicatas
