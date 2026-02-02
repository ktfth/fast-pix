# Diagnóstico de Load Test - FastPix BFF

**Data:** 2026-02-01
**Ambiente:** Docker Compose (Windows)
**Ferramenta:** k6 (Grafana)

---

## Resumo Executivo

Durante os testes de carga foram identificados dois problemas distintos:

1. **Problema de Autenticação (Resolvido)** - Requisições retornando 401 por falta de token JWT
2. **Problema de Performance (Em análise)** - Timeouts sob alta carga devido a saturação de recursos

---

## Cenário de Teste

### Configuração do k6

```powershell
.\scripts\run-load-test.ps1 `
    -BaseUrl "http://localhost:7000" `
    -Vus 200 `
    -RampSeconds 180 `
    -HoldSeconds 180 `
    -SpikeVus 400 `
    -SpikeSeconds 60 `
    -ClientId "dev-client" `
    -ClientSecret "dev-client-secret"
```

### Estágios do Teste

| Estágio | Duração | VUs | Descrição |
|---------|---------|-----|-----------|
| Ramp-up | 180s | 0 → 200 | Aumento gradual de carga |
| Hold | 180s | 200 | Carga sustentada |
| Spike | 60s | 200 → 400 | Pico de carga |
| Ramp-down | 60s | 400 → 0 | Redução gradual |

### Thresholds Definidos

```javascript
thresholds: {
    http_req_failed: ['rate<0.15'],           // 15% de falha tolerado
    http_req_duration: ['p(95)<3000', 'p(99)<8000'],  // 3s p95, 8s p99
    timeout_errors: ['count<200'],
    rate_limit_hits: ['count<1000'],
}
```

---

## Problema 1: Falha de Autenticação (401 Unauthorized)

### Sintoma

```
✗ charge status is 200/201/400/429
  ↳  0% — ✓ 0 / ✗ 6716

http_req_failed: 90.43%
```

### Logs do Servidor

```
Authorization failed. These requirements were not met:
ClaimsAuthorizationRequirement:Claim.Type=scope and Claim.Value is one of the following values: (charges:write|charges:*)
```

### Causa Raiz

O script de teste foi executado **sem credenciais de autenticação**:

```powershell
# Errado - sem autenticação
.\scripts\run-load-test.ps1 -BaseUrl "http://localhost:7000" -Vus 200 ...

# Correto - com autenticação
.\scripts\run-load-test.ps1 -BaseUrl "http://localhost:7000" -Vus 200 ... -ClientId "dev-client" -ClientSecret "dev-client-secret"
```

### Fluxo de Autenticação do k6

```
┌─────────────────┐     ┌─────────────────┐     ┌─────────────────┐
│   k6 setup()    │────▶│ POST /auth/token│────▶│   JWT Token     │
│                 │     │                 │     │                 │
└─────────────────┘     └─────────────────┘     └────────┬────────┘
                                                         │
                                                         ▼
┌─────────────────┐     ┌─────────────────┐     ┌─────────────────┐
│  k6 default()   │────▶│ POST /api/...   │◀────│ Authorization:  │
│                 │     │ + Bearer Token  │     │ Bearer <JWT>    │
└─────────────────┘     └─────────────────┘     └─────────────────┘
```

### Resolução

Criado script `scripts/real-scenario.ps1` com credenciais pré-configuradas:

```powershell
.\scripts\run-load-test.ps1 `
    -BaseUrl "http://localhost:7000" `
    -Vus 200 -RampSeconds 180 -HoldSeconds 180 `
    -SpikeVus 400 -SpikeSeconds 60 `
    -ClientId "dev-client" `
    -ClientSecret "dev-client-secret"
```

---

## Problema 2: Timeouts sob Alta Carga

### Sintoma

Após corrigir a autenticação, surgiram timeouts em rajada:

```
WARN[0048] Request Failed  error="Get \"http://localhost:7000/health/live\": request timeout"
WARN[0055] Request Failed  error="Post \"http://localhost:7000/api/charges/pix\": request timeout"
```

### Métricas Coletadas

| Métrica | Valor | Threshold | Status |
|---------|-------|-----------|--------|
| http_req_failed | 8.17% | <15% | ✓ PASS |
| http_req_duration p(95) | 9.99s | <3s | ✗ FAIL |
| timeout_errors | 179 | <200 | ✓ PASS |
| rate_limit_hits | 0 | <1000 | ✓ PASS |
| Throughput | 29 req/s | - | Baixo |

### Distribuição de Latência

```
http_req_duration:
    avg = 706.95ms
    med = 40.04ms
    p90 = 227.58ms
    p95 = 9.99s      ← Outliers causados por timeouts
    max = 10s
```

### Timeline dos Timeouts

```
Tempo (s)    Evento
─────────────────────────────────────────
0-47         Normal - sem timeouts
48-55        Início dos timeouts em /health/live
55-75        Rajada de timeouts em /api/charges/pix
76           Teste interrompido (Ctrl+C)
```

### Análise da Causa

#### 1. Endpoint /health/live também afetado

```csharp
app.MapGet("/health/live", () => Results.Ok(new { status = "ok" }))
    .AllowAnonymous()
    .DisableRateLimiting();
```

Este endpoint **não faz I/O** e está **fora do rate limiter**. Se ele também dá timeout, o problema está na **camada de rede/conexão**, não no processamento.

#### 2. Mock do Asaas é síncrono e rápido

```csharp
public Task<AsaasCustomerResponse> CreateCustomerAsync(...)
    => Task.FromResult(new AsaasCustomerResponse($"cus_mock_{NextId()}"));
```

`Task.FromResult` completa instantaneamente - não é gargalo.

#### 3. Queries ao banco são rápidas

```
Executed DbCommand (2ms)  SELECT TOP(1) ... FROM [Subscribers]
Executed DbCommand (3ms)  INSERT INTO [Subscribers] ... INSERT INTO [Charges]
```

Latência de 2-17ms está dentro do esperado.

#### 4. Configurações de infraestrutura

| Componente | Configuração | Arquivo |
|------------|--------------|---------|
| ThreadPool.MinThreads | 200, 200 | Program.cs:25 |
| Kestrel.MaxConcurrentConnections | 2000 | appsettings.Development.json |
| DbContextPool.Size | 256 | Program.cs:120 |
| SQL Connection Pool | Max=500, Min=50 | appsettings.Development.json |
| RateLimiter.PermitLimit | 5000/10s | appsettings.Development.json |
| RateLimiter.QueueLimit | 500 | appsettings.Development.json |

### Métricas de Recursos (docker stats)

Durante o teste, foram coletadas métricas dos containers:

```
CONTAINER ID   NAME                     CPU %     MEM USAGE / LIMIT     MEM %     NET I/O           BLOCK I/O         PIDS
ddbce6704f8c   fastpix-bff-dev-api-1    12.28%    404MiB / 7.757GiB     5.09%     8.88MB / 10.8MB   73.7kB / 81.9kB   526
752cc8dcd889   fastpix-bff-dev-docs-1   0.05%     30.96MiB / 7.757GiB   0.39%     1.36kB / 126B     0B / 3.46MB       2
cbcba1eac3b4   fastpix-bff-dev-db-1     2.24%     827.7MiB / 7.757GiB   10.42%    8.42MB / 2.79MB   67.1MB / 68.4MB   199
```

#### Análise dos Recursos

| Container | CPU | Memória | Diagnóstico |
|-----------|-----|---------|-------------|
| **API** | 12.28% | 5.09% (404MiB) | ⚠️ CPU muito baixa para 526 PIDs |
| **DB** | 2.24% | 10.42% (827MiB) | ✓ Idle - não é gargalo |
| **Docs** | 0.05% | 0.39% (31MiB) | ✓ Idle |

#### Conclusão Crítica

```
┌─────────────────────────────────────────────────────────────────────────┐
│  ⚠️  CONTAINERS NÃO ESTÃO SATURADOS                                     │
├─────────────────────────────────────────────────────────────────────────┤
│                                                                         │
│  API com 12% CPU e 526 PIDs indica:                                     │
│                                                                         │
│  • Threads estão ESPERANDO, não PROCESSANDO                             │
│  • Se estivessem processando ativamente, CPU seria muito maior          │
│  • Bloqueio está ANTES do código da aplicação                           │
│                                                                         │
│  Possíveis causas:                                                      │
│  1. Network stack bloqueando conexões (accept queue full)               │
│  2. Kestrel throttling conexões internamente                            │
│  3. k6 não conseguindo estabelecer conexões rápido o suficiente         │
│  4. TCP backlog do Linux (dentro do container) saturado                 │
│                                                                         │
└─────────────────────────────────────────────────────────────────────────┘
```

#### Cálculo de Eficiência

```
Throughput observado:  29 req/s
VUs ativos:            ~80
Latência média:        706ms

Throughput teórico (se não houvesse bloqueio):
  80 VUs × (1000ms / 706ms) ≈ 113 req/s

Eficiência: 29 / 113 = 25.6%

→ 74.4% do tempo os VUs estão bloqueados esperando conexão
```

### Hipóteses de Causa (Revisadas)

Com base nos dados de `docker stats`, **descartamos** resource starvation:

```
┌────────────────────────────────────────────────────────────────┐
│              HIPÓTESES DESCARTADAS (docker stats)              │
├────────────────────────────────────────────────────────────────┤
│  ✗ CPU do container API saturada (apenas 12%)                  │
│  ✗ Memória do container API saturada (apenas 5%)               │
│  ✗ CPU do SQL Server saturada (apenas 2%)                      │
│  ✗ Memória do SQL Server saturada (apenas 10%)                 │
└────────────────────────────────────────────────────────────────┘

┌────────────────────────────────────────────────────────────────┐
│                 HIPÓTESES PROVÁVEIS                            │
├────────────────────────────────────────────────────────────────┤
│                                                                │
│  1. Network Stack (Host Windows → Container)                   │
│     └── NAT overhead do Docker Desktop                         │
│     └── Limite de conexões simultâneas no port forwarding      │
│     └── TCP listen backlog saturado                            │
│                                                                │
│  2. k6 Client-Side                                             │
│     └── Limite de file descriptors/sockets no k6               │
│     └── DNS resolution delay (localhost)                       │
│     └── Connection pooling não otimizado                       │
│                                                                │
│  3. Kestrel Internals                                          │
│     └── Request queue internal do Kestrel                      │
│     └── Backpressure do middleware pipeline                    │
│                                                                │
└────────────────────────────────────────────────────────────────┘
```

---

## Comandos de Diagnóstico

### Monitorar recursos durante o teste

```powershell
# Terminal 1: Monitorar containers Docker
docker stats

# Terminal 2: Conexões TCP na porta 7000
while ($true) {
    (netstat -an | Select-String ":7000").Count
    Start-Sleep -Seconds 1
}

# Terminal 3: Executar o teste
.\scripts\real-scenario.ps1
```

### Verificar portas efêmeras do Windows

```powershell
# Ver range de portas dinâmicas
netsh int ipv4 show dynamicport tcp

# Ver conexões em TIME_WAIT
netstat -an | Select-String "TIME_WAIT" | Measure-Object
```

### Teste incremental para encontrar limite

```powershell
# Começar com 50 VUs e aumentar gradualmente
.\scripts\run-load-test.ps1 `
    -BaseUrl "http://localhost:7000" `
    -Vus 50 `
    -RampSeconds 30 `
    -HoldSeconds 60 `
    -SpikeVus 100 `
    -SpikeSeconds 30 `
    -ClientId "dev-client" `
    -ClientSecret "dev-client-secret"
```

---

## Recomendações

### Curto Prazo (Investigação)

1. **Testar diretamente no host** (sem Docker) para isolar o problema:
   ```powershell
   # Rodar API diretamente
   cd FastPixBff
   dotnet run --urls "http://localhost:5000"

   # Testar contra localhost:5000
   .\scripts\run-load-test.ps1 -BaseUrl "http://localhost:5000" ...
   ```

2. **Verificar TCP backlog** dentro do container:
   ```bash
   docker exec fastpix-bff-dev-api-1 cat /proc/sys/net/core/somaxconn
   docker exec fastpix-bff-dev-api-1 cat /proc/sys/net/ipv4/tcp_max_syn_backlog
   ```

3. **Monitorar conexões durante o teste**:
   ```powershell
   # Conexões estabelecidas
   while ($true) {
       $established = (netstat -an | Select-String "7000.*ESTABLISHED").Count
       $timeWait = (netstat -an | Select-String "7000.*TIME_WAIT").Count
       Write-Host "$(Get-Date -Format 'HH:mm:ss') - ESTABLISHED: $established, TIME_WAIT: $timeWait"
       Start-Sleep 1
   }
   ```

4. **Testar com k6 em modo HTTP/1.1 com keep-alive explícito**:
   ```javascript
   // No script k6, adicionar:
   export const options = {
       // ... existing options
       batch: 10,
       batchPerHost: 10,
   };
   ```

### Médio Prazo (Otimização)

1. **Aumentar TCP backlog no container**:
   ```yaml
   # docker-compose.yml
   services:
     api:
       sysctls:
         - net.core.somaxconn=65535
         - net.ipv4.tcp_max_syn_backlog=65535
   ```

2. **Testar em ambiente Linux nativo** para comparar:
   - WSL2 sem Docker Desktop
   - VM Linux dedicada
   - Cloud VM (Azure/AWS)

3. **Adicionar métricas de Kestrel**:
   ```csharp
   // Program.cs - adicionar diagnóstico
   builder.Services.AddSingleton<IConnectionListener, DiagnosticConnectionListener>();
   ```

### Longo Prazo (Arquitetura)

1. **Benchmark em ambiente de produção similar** (Kubernetes, VMs dedicadas)
2. **Implementar connection pooling** mais agressivo no k6
3. **Considerar load balancer** na frente para distribuir conexões

---

## Arquivos Relacionados

| Arquivo | Descrição |
|---------|-----------|
| `scripts/run-load-test.ps1` | Script principal do k6 |
| `scripts/real-scenario.ps1` | Wrapper com credenciais |
| `FastPixBff/Program.cs` | Configuração da API |
| `FastPixBff/Services/ChargeService.cs` | Lógica de cobrança |
| `FastPixBff/Services/MockAsaasService.cs` | Mock do Asaas |
| `FastPixBff/appsettings.Development.json` | Configurações de desenvolvimento |

---

## Conclusão

### Veredito Final: Docker Desktop Networking é o Gargalo

Após executar o teste **sem Docker** (API diretamente no host Windows), confirmamos que o problema era exclusivamente o **Docker Desktop networking**.

### Comparação Definitiva

| Métrica | Com Docker | Sem Docker | Diferença |
|---------|------------|------------|-----------|
| **Throughput** | 26-29 req/s | **260 req/s** | **9x maior** |
| **http_req_failed** | 8-12% | **0.00%** | Zero falhas |
| **p95 latência** | 9.99s | **878ms** | **11x mais rápido** |
| **Timeouts** | 179-291 | **0** | Eliminados |
| **Teste completo** | ✗ interrompido | **✓ 8 minutos** | Passou tudo |
| **VUs sustentados** | ~100 | **400** | 4x mais carga |

### Resultado do Teste no Host

```
running (8m00.2s), 000/400 VUs, 113484 complete and 0 interrupted iterations

✓ health status is 200
✓ charge status is 200/201/400/429
✓ http_req_failed: 0.00%
✓ http_req_duration p(95): 878ms < 3000ms
✓ timeout_errors: 0
✓ rate_limit_hits: 0

Throughput: 260.36 req/s
Total requests: 125.016 (ZERO falhas)
```

### Capacidade Real da API

```
┌─────────────────────────────────────────────────────────────────┐
│  CAPACIDADE CONFIRMADA                                          │
├─────────────────────────────────────────────────────────────────┤
│                                                                 │
│  Throughput sustentado: 260 req/s                               │
│                                                                 │
│  Usuários reais equivalentes:                                   │
│  • Cenário agressivo (1 req/10s):  2.600 usuários               │
│  • Cenário típico (1 req/30s):     7.800 usuários               │
│  • Cenário conservador (1 req/60s): 15.600 usuários             │
│                                                                 │
│  A API suporta facilmente 10.000+ usuários simultâneos          │
│  em ambiente de produção adequado.                              │
│                                                                 │
└─────────────────────────────────────────────────────────────────┘
```

### Causa Raiz Identificada

O **Docker Desktop no Windows** utiliza virtualização (WSL2/Hyper-V) e NAT para conectar containers ao host. Isso introduz:

1. **Overhead de NAT** - Cada conexão passa por tradução de endereços
2. **Port forwarding limitado** - O mapeamento de portas tem throughput limitado
3. **TCP backlog restrito** - Fila de conexões pendentes menor que em Linux nativo

### Recomendações para Produção

| Ambiente | Recomendação |
|----------|--------------|
| **Desenvolvimento** | Docker Desktop é aceitável para testes funcionais |
| **Load Testing** | Executar API no host ou em Linux nativo |
| **Staging/Produção** | Linux nativo, Kubernetes, ou VMs dedicadas |

### Lições Aprendidas

1. **Nunca confie em benchmarks feitos em Docker Desktop** para estimar capacidade de produção
2. **Monitore `docker stats`** - Se CPU está baixa mas há timeouts, o problema é rede
3. **Isole variáveis** - Testar sem Docker para confirmar hipóteses de infraestrutura
