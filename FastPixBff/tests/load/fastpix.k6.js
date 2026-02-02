import http from "k6/http";
import { check, sleep } from "k6";

export const options = {
  vus: Number(__ENV.VUS || 5),
  duration: __ENV.DURATION || "30s",
};

const baseUrl = __ENV.BASE_URL || "http://localhost:5180";
const clientId = __ENV.CLIENT_ID || "dev-client";
const clientSecret = __ENV.CLIENT_SECRET || "dev-client-secret";
const accessTokenEnv = __ENV.ACCESS_TOKEN;

function getToken() {
  if (accessTokenEnv) {
    return accessTokenEnv;
  }

  const payload = JSON.stringify({ clientId, clientSecret });
  const res = http.post(`${baseUrl}/auth/token`, payload, {
    headers: { "Content-Type": "application/json" },
  });

  check(res, {
    "auth status 200": (r) => r.status === 200,
  });

  const json = res.json();
  return json.accessToken;
}

export default function () {
  const token = getToken();
  const headers = {
    Authorization: `Bearer ${token}`,
    "Content-Type": "application/json",
  };

  // Endpoint raiz
  const rootRes = http.get(`${baseUrl}/`, { headers });
  check(rootRes, { "root 200": (r) => r.status === 200 });

  // Criar cobranca
  const createPayload = JSON.stringify({
    name: "Carga Teste",
    cpfCnpj: "12345678901",
    amount: 10.5,
    description: "Carga k6",
    externalReference: `K6-${Date.now()}`,
  });
  const createRes = http.post(`${baseUrl}/api/charges/pix`, createPayload, {
    headers,
  });

  check(createRes, {
    "create 200": (r) => r.status === 200,
  });

  const createJson = createRes.json();
  const paymentId = createJson.paymentId;

  if (paymentId) {
    const getRes = http.get(`${baseUrl}/api/charges/${paymentId}`, { headers });
    check(getRes, { "get 200": (r) => r.status === 200 });
  }

  sleep(1);
}
