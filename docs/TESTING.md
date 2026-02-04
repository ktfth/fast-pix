# Guia de Testes - FastPix BFF API

## Visão Geral

Este documento descreve como testar a API FastPix BFF usando diferentes ferramentas e estratégias.

---

## Executar testes via Tilt (recomendado)

Com o Tilt rodando (`tilt up`), os testes são disparados manualmente pelo dashboard em `http://localhost:10350`.

Os recursos de teste ficam agrupados na label **tests** e não iniciam automaticamente:

| Recurso   | O que executa                         |
|-----------|---------------------------------------|
| newman    | Fluxo completo E2E (Postman/Newman)   |
| specs     | Testes BDD (SpecFlow)                 |
| load-test | Teste de carga k6 via PowerShell      |

Para disparar: clique no recurso desejado no dashboard do Tilt e pressione o botao de trigger.

---

## Estrutura de Testes

```
fast-pix-bff/
├── FastPixBff.Specs/           # Testes SpecFlow (BDD)
│   ├── Features/               # Arquivos .feature (Gherkin)
│   └── StepDefinitions/        # Implementação dos steps
├── postman/                    # Collection e Environments
│   ├── FastPix-BFF.postman_collection.json
│   └── environments/
│       ├── local.postman_environment.json
│       ├── sandbox.postman_environment.json
│       └── production.postman_environment.json
└── tests/
    └── newman/                 # Scripts de teste Newman
        ├── run-tests.sh        # Script Linux/Mac
        ├── run-tests.bat       # Script Windows
        └── package.json        # npm scripts
```

---

## 1. Testes Unitários e BDD (SpecFlow)

### Executar todos os testes
```bash
cd fast-pix-bff
dotnet test
```

### Executar com detalhes
```bash
dotnet test --logger "console;verbosity=detailed"
```

### Executar testes específicos
```bash
dotnet test --filter "FullyQualifiedName~CriarCobrancaPix"
```

### Gerar relatório de cobertura
```bash
dotnet test --collect:"XPlat Code Coverage"
```

---

## 2. Testes de API (Postman/Newman)

### Pré-requisitos
```bash
npm install -g newman newman-reporter-htmlextra
```

### Importar no Postman
1. Abra o Postman
2. Clique em **Import**
3. Selecione `postman/FastPix-BFF.postman_collection.json`
4. Importe os environments de `postman/environments/`

### Executar via Newman

#### Todos os testes (local)
```bash
cd tests/newman
npm test
```

#### Smoke tests (apenas health checks)
```bash
npm run test:smoke
```

#### Fluxo completo
```bash
npm run test:flow
```

#### Com relatório HTML
```bash
npm run test:report
# Relatório gerado em: tests/newman/reports/report.html
```

#### Para CI/CD (JUnit)
```bash
npm run test:ci
# Relatório gerado em: tests/newman/reports/junit.xml
```

### Scripts Disponíveis

| Script | Descrição |
|--------|-----------|
| `npm test` | Testa ambiente local |
| `npm run test:local` | Testa ambiente local |
| `npm run test:sandbox` | Testa ambiente sandbox |
| `npm run test:production` | Testa ambiente produção |
| `npm run test:smoke` | Apenas health checks |
| `npm run test:flow` | Fluxo completo E2E |
| `npm run test:report` | Gera relatório HTML |
| `npm run test:ci` | Formato JUnit para CI |

---

## 3. Cenários de Teste

### Health Check

| Cenário | Endpoint | Esperado |
|---------|----------|----------|
| Liveness | GET /health/live | 200 + `{"status":"ok"}` |
| Readiness | GET /health/ready | 200 ou 503 |
| Detalhado | GET /health | 200 + status de componentes |

### Criar Cobrança Pix

| Cenário | Dados | Esperado |
|---------|-------|----------|
| Sucesso completo | Todos os campos | 200 + paymentId, qrCode |
| Campos mínimos | name, cpfCnpj, amount | 200 + paymentId |
| Sem nome | cpfCnpj, amount | 400 + erro validação |
| Sem CPF | name, amount | 400 + erro validação |
| Valor zero | name, cpfCnpj, amount=0 | 400 + erro validação |
| CPF inválido | cpfCnpj="123" | 400 + erro validação |
| CNPJ | cpfCnpj=14 dígitos | 200 + paymentId |

### Consultar Cobrança

| Cenário | Dados | Esperado |
|---------|-------|----------|
| Cobrança existente | paymentId válido | 200 + status |
| Cobrança inexistente | paymentId inválido | 404 ou erro Asaas |

### Webhook

| Cenário | Dados | Esperado |
|---------|-------|----------|
| Evento válido | PAYMENT_CONFIRMED | 200 + `{"received":true}` |
| Payload inválido | JSON inválido | 400 + erro |
| Token inválido | Header errado | 401 |
| Sem token (config sem) | Sem header | 200 |

### Open Finance (Belvo)

| Cenário | Dados | Esperado |
|---------|-------|----------|
| Mock habilitado | documentId válido + claimedAmount | 200 + `decision` |
| Sem documentId | documentId vazio | 400 + erro validação |
| Valor inválido | claimedAmount <= 0 | 400 + erro validação |

---

## 4. Testes de Carga (Exemplo k6)

### Instalar k6
```bash
# Windows (chocolatey)
choco install k6

# Linux
sudo apt install k6

# Mac
brew install k6
```

### Script de exemplo
```javascript
// tests/load/smoke.js
import http from 'k6/http';
import { check, sleep } from 'k6';

export const options = {
  vus: 10,        // 10 usuários virtuais
  duration: '30s', // por 30 segundos
  thresholds: {
    http_req_duration: ['p(95)<500'], // 95% < 500ms
    http_req_failed: ['rate<0.01'],   // < 1% de erro
  },
};

const BASE_URL = __ENV.BASE_URL || 'http://localhost:5180';
const ACCESS_TOKEN = __ENV.ACCESS_TOKEN || 'SEU_TOKEN';

export default function () {
  // Health check
  const healthRes = http.get(`${BASE_URL}/health/live`);
  check(healthRes, {
    'health status is 200': (r) => r.status === 200,
  });

  // Criar cobrança
  const payload = JSON.stringify({
    name: `Load Test User ${__VU}`,
    cpfCnpj: '12345678901',
    amount: 100.00,
  });

  const chargeRes = http.post(`${BASE_URL}/api/charges/pix`, payload, {
    headers: {
      'Content-Type': 'application/json',
      'Authorization': `Bearer ${ACCESS_TOKEN}`,
    },
  });

  check(chargeRes, {
    'charge status is 200': (r) => r.status === 200,
    'charge has paymentId': (r) => JSON.parse(r.body).paymentId !== undefined,
  });

  sleep(1);
}
```

### Teste profundo (alta demanda)

Script: `tests/load/high-load.js`

Execucao via PowerShell:
```powershell
.\scripts\run-load-test.ps1 -BaseUrl "http://localhost:5180" -Vus 200 -RampSeconds 180 -HoldSeconds 180 -SpikeVus 400 -SpikeSeconds 60 -AccessToken "SEU_TOKEN"
```

### Executar
```bash
k6 run tests/load/smoke.js
```

---

## 5. CI/CD Integration

### GitHub Actions
```yaml
# .github/workflows/test.yml
name: API Tests

on: [push, pull_request]

jobs:
  test:
    runs-on: ubuntu-latest

    services:
      sqlserver:
        image: mcr.microsoft.com/mssql/server:2022-latest
        env:
          SA_PASSWORD: YourStrong!Passw0rd
          ACCEPT_EULA: Y
        ports:
          - 1433:1433

    steps:
      - uses: actions/checkout@v4

      - name: Setup .NET
        uses: actions/setup-dotnet@v4
        with:
          dotnet-version: '10.0.x'

      - name: Setup Node.js
        uses: actions/setup-node@v4
        with:
          node-version: '20'

      - name: Restore dependencies
        run: dotnet restore

      - name: Build
        run: dotnet build --no-restore

      - name: Run SpecFlow tests
        run: dotnet test --no-build

      - name: Start API
        run: |
          dotnet run --project FastPixBff &
          sleep 10

      - name: Install Newman
        run: npm install -g newman

      - name: Run Newman tests
        run: |
          newman run postman/FastPix-BFF.postman_collection.json \
            -e postman/environments/local.postman_environment.json \
            -r cli,junit \
            --reporter-junit-export results.xml

      - name: Publish Test Results
        uses: dorny/test-reporter@v1
        if: always()
        with:
          name: Newman Tests
          path: results.xml
          reporter: java-junit
```

---

## 6. Checklist de Testes

### Antes do Deploy

- [ ] Todos os testes SpecFlow passando
- [ ] Smoke tests Newman passando
- [ ] Fluxo completo E2E passando
- [ ] Health checks respondendo
- [ ] Rate limiting funcionando
- [ ] Validações retornando erros corretos
- [ ] Webhook autenticação funcionando

### Pós-Deploy

- [ ] Health check em produção
- [ ] Criar cobrança de teste (sandbox)
- [ ] Verificar logs de erro
- [ ] Monitorar métricas de latência

---

## 7. Troubleshooting

### Erro: Newman não encontrado
```bash
npm install -g newman
```

### Erro: Conexão recusada
```bash
# Verificar se a API está rodando
curl http://localhost:5180/health/live
```

### Erro: Testes falhando por timeout
```bash
# Aumentar timeout no Newman
newman run collection.json --timeout-request 30000
```

### Erro: Rate limiting
```bash
# Aguardar 1 minuto ou aumentar limite em appsettings.Development.json
```
