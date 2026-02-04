import http from 'k6/http';
import { check, sleep } from 'k6';

export const options = {
  stages: [
    { duration: '2m', target: 50 },
    { duration: '3m', target: 200 },
    { duration: '3m', target: 200 },
    { duration: '1m', target: 400 },
    { duration: '2m', target: 0 },
  ],
  thresholds: {
    http_req_failed: ['rate<0.02'],
    http_req_duration: ['p(95)<750', 'p(99)<1500'],
  },
};

const baseUrl = __ENV.BASE_URL || 'http://localhost:7000';
const token = __ENV.AUTH_TOKEN || '';

function authHeaders() {
  if (token) {
    return { Authorization: `Bearer ${token}`, 'Content-Type': 'application/json' };
  }
  return { 'Content-Type': 'application/json' };
}

export default function () {
  const health = http.get(`${baseUrl}/health/live`);
  check(health, {
    'health status is 200': (r) => r.status === 200,
  });

  const payload = JSON.stringify({
    name: `Load Test User ${__VU}`,
    cpfCnpj: '12345678901',
    amount: 10.0,
    description: 'Carga k6',
  });

  const charge = http.post(`${baseUrl}/api/charges/pix`, payload, {
    headers: authHeaders(),
  });

  check(charge, {
    'charge status is 200/201/400': (r) => [200, 201, 400].includes(r.status),
  });

  sleep(1);
}
