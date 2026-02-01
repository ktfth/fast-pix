param(
  [string]$BaseUrl = "http://localhost:5177",
  [int]$Vus = 200,
  [int]$RampSeconds = 180,
  [int]$HoldSeconds = 180,
  [int]$SpikeVus = 400,
  [int]$SpikeSeconds = 60,
  [string]$AuthToken = ""
)

$ErrorActionPreference = "Stop"

if (-not (Get-Command k6 -ErrorAction SilentlyContinue)) {
  Write-Host "k6 nao encontrado. Instale com: winget install k6 -e" -ForegroundColor Yellow
  Write-Host "Ou: choco install k6" -ForegroundColor Yellow
  exit 1
}

$env:BASE_URL = $BaseUrl
$env:AUTH_TOKEN = $AuthToken

# Gera um script de carga dinamico baseado nos parametros
$script = @'
import http from 'k6/http';
import { check, sleep } from 'k6';

export const options = {
  stages: [
    { duration: '__RAMP__s', target: __VUS__ },
    { duration: '__HOLD__s', target: __VUS__ },
    { duration: '__SPIKE__s', target: __SPIKEVUS__ },
    { duration: '60s', target: 0 },
  ],
  thresholds: {
    http_req_failed: ['rate<0.02'],
    http_req_duration: ['p(95)<750', 'p(99)<1500'],
  },
};

const baseUrl = __ENV.BASE_URL || 'http://localhost:5177';
const token = __ENV.AUTH_TOKEN || '';

function authHeaders() {
  if (token) {
    return { Authorization: 'Bearer ' + token, 'Content-Type': 'application/json' };
  }
  return { 'Content-Type': 'application/json' };
}

export default function () {
  const health = http.get(baseUrl + '/health/live');
  check(health, { 'health status is 200': (r) => r.status === 200 });

  const payload = JSON.stringify({
    name: 'Load Test User ' + __VU,
    cpfCnpj: '12345678901',
    amount: 10.0,
    description: 'Carga k6',
  });

  const charge = http.post(baseUrl + '/api/charges/pix', payload, { headers: authHeaders() });
  check(charge, { 'charge status is 200/201/400': (r) => [200, 201, 400].includes(r.status) });

  sleep(1);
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
