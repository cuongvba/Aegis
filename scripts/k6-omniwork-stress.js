import http from 'k6/http';
import { check, sleep } from 'k6';

export const options = {
  stages: [
    { duration: '15s', target: 20 },
    { duration: '30s', target: 50 },
    { duration: '15s', target: 0 },
  ],
  thresholds: {
    http_req_failed: ['rate<0.01'],
    http_req_duration: ['p(95)<500'],
  },
};

const BASE = __ENV.BASE_URL || 'http://localhost:3000';

export default function () {
  const kpiRes = http.get(`${BASE}/api/omniwork/kpi?includeItIsms=true`);
  check(kpiRes, { 'kpi 200': (r) => r.status === 200 });

  const itemsRes = http.get(`${BASE}/api/omniwork/items?page=1&pageSize=20`);
  check(itemsRes, { 'items 200': (r) => r.status === 200 });

  const geoRes = http.post(
    `${BASE}/api/omniwork/geo/verify`,
    JSON.stringify({ userLat: 21.02855, userLng: 105.80485, siteLat: 21.028511, siteLng: 105.804817, radiusMeters: 100 }),
    { headers: { 'Content-Type': 'application/json' } }
  );
  check(geoRes, { 'geo 200': (r) => r.status === 200 });

  sleep(0.5);
}
