param(
  [string]$BaseUrl = "http://localhost:5177",
  [int]$Vus = 200,
  [int]$RampSeconds = 180,
  [int]$HoldSeconds = 180,
  [int]$SpikeVus = 400,
  [int]$SpikeSeconds = 60,
  [string]$AuthToken = "",
  [string]$ClientId = "",
  [string]$ClientSecret = "",
  [int]$HealthTimeoutSeconds = 5
)

$ErrorActionPreference = "Stop"

if (-not (Get-Command k6 -ErrorAction SilentlyContinue)) {
  Write-Host "k6 nao encontrado. Instale com: winget install k6 -e" -ForegroundColor Yellow
  Write-Host "Ou: choco install k6" -ForegroundColor Yellow
  exit 1
}

$env:BASE_URL = $BaseUrl
$env:AUTH_TOKEN = $AuthToken
$env:CLIENT_ID = $ClientId
$env:CLIENT_SECRET = $ClientSecret

# preflight de health para evitar rodar contra porta errada/offline
try {
  $healthUrl = "$BaseUrl/health/live"
  $null = Invoke-WebRequest -Uri $healthUrl -TimeoutSec $HealthTimeoutSeconds -UseBasicParsing
} catch {
  Write-Host "Health check falhou em $healthUrl. Verifique se a API esta no ar e a porta esta correta." -ForegroundColor Red
  exit 1
}

# Gera um script de carga dinamico baseado nos parametros
$script = @'
import http from 'k6/http';
import { check, sleep } from 'k6';
import { Counter, Trend } from 'k6/metrics';

// Metricas customizadas para melhor observabilidade
const timeoutErrors = new Counter('timeout_errors');
const rateLimitHits = new Counter('rate_limit_hits');
const chargeLatency = new Trend('charge_latency');

export const options = {
  stages: [
    { duration: '__RAMP__s', target: __VUS__ },
    { duration: '__HOLD__s', target: __VUS__ },
    { duration: '__SPIKE__s', target: __SPIKEVUS__ },
    { duration: '60s', target: 0 },
  ],
  thresholds: {
    http_req_failed: ['rate<0.15'],           // 15% de falha tolerado para load test
    http_req_duration: ['p(95)<3000', 'p(99)<8000'],  // 3s p95, 8s p99
    timeout_errors: ['count<200'],
    rate_limit_hits: ['count<1000'],
  },
  // Configuracoes de conexao para alta carga
  noConnectionReuse: false,           // Reutilizar conexoes HTTP
  noVUConnectionReuse: false,         // Reutilizar conexoes entre iteracoes
  minIterationDuration: '500ms',      // Minimo entre iteracoes para evitar saturacao
  discardResponseBodies: false,       // Manter bodies para debug
  httpDebug: '',                      // Desabilitado para performance
};

const baseUrl = __ENV.BASE_URL || 'http://localhost:5177';
const token = __ENV.AUTH_TOKEN || '';
const clientId = __ENV.CLIENT_ID || '';
const clientSecret = __ENV.CLIENT_SECRET || '';

// Timeouts agressivos para evitar acumulo de conexoes
const defaultParams = {
  timeout: '10s',          // timeout por request
  tags: { name: 'default' },
};

export function setup() {
  if (token) {
    return { token };
  }
  if (!clientId || !clientSecret) {
    return { token: '' };
  }

  const payload = JSON.stringify({ clientId, clientSecret });
  const res = http.post(baseUrl + '/auth/token', payload, {
    headers: { 'Content-Type': 'application/json' },
    timeout: '15s',
    tags: { name: 'auth' },
  });

  if (res.status !== 200) {
    console.warn('Auth failed:', res.status, res.body);
    return { token: '' };
  }

  const body = res.json();
  return { token: body && body.accessToken ? body.accessToken : '' };
}

function authHeaders(tokenValue) {
  if (tokenValue) {
    return { Authorization: 'Bearer ' + tokenValue, 'Content-Type': 'application/json' };
  }
  return { 'Content-Type': 'application/json' };
}

function handleResponse(res, checkName) {
  if (res.error_code === 1050) {  // timeout
    timeoutErrors.add(1);
    console.warn('Request Failed', { error: res.error });
    return false;
  }
  if (res.status === 429) {  // rate limited
    rateLimitHits.add(1);
    return false;
  }
  return true;
}

export default function (data) {
  const jwt = data && data.token ? data.token : token;

  // Health check apenas a cada 10 iteracoes para reduzir carga
  if (__ITER % 10 === 0) {
    const health = http.get(baseUrl + '/health/live', {
      timeout: '3s',
      tags: { name: 'health' },
    });

    const healthOk = handleResponse(health, 'health');
    check(health, {
      'health status is 200': (r) => healthOk && r.status === 200,
    });
  }

  // Cobranca PIX - CPF unico por VU para evitar conflitos de subscriber
  const cpf = String(10000000000 + __VU * 1000 + (__ITER % 1000)).slice(0, 11);
  const payload = JSON.stringify({
    name: 'Load Test User ' + __VU,
    cpfCnpj: cpf,
    amount: 10.0 + (__ITER % 100) / 100,
    description: 'Carga k6 iter ' + __ITER,
  });

  const chargeStart = Date.now();
  const charge = http.post(baseUrl + '/api/charges/pix', payload, {
    headers: authHeaders(jwt),
    timeout: '10s',
    tags: { name: 'charge' },
  });
  chargeLatency.add(Date.now() - chargeStart);

  const chargeOk = handleResponse(charge, 'charge');
  check(charge, {
    'charge status is 200/201/400/429': (r) => chargeOk && [200, 201, 400, 429].includes(r.status),
  });

  // Sleep minimo - o minIterationDuration ja controla o ritmo
  sleep(0.3 + Math.random() * 0.5);
}
'@

$script = $script.Replace('__RAMP__', $RampSeconds.ToString())
$script = $script.Replace('__HOLD__', $HoldSeconds.ToString())
$script = $script.Replace('__SPIKE__', $SpikeSeconds.ToString())
$script = $script.Replace('__VUS__', $Vus.ToString())
$script = $script.Replace('__SPIKEVUS__', $SpikeVus.ToString())

$tmp = Join-Path $env:TEMP "fastpix-k6-load.js"
$script | Set-Content -Encoding UTF8 $tmp

Write-Host "Rodando k6 com BASE_URL=$BaseUrl" -ForegroundColor Cyan
k6 run $tmp
