export const BASE_URL = (__ENV.BASE_URL || 'http://localhost:80').replace(/\/+$/, '');

export const CONTENTION_VUS = parseInt(__ENV.VUS || '50', 10);
export const READ_VUS = parseInt(__ENV.VUS || '20', 10);
export const READ_DURATION = __ENV.DURATION || '30s';

export const CDC_POLL_MAX_ATTEMPTS = parseInt(__ENV.CDC_POLL_MAX_ATTEMPTS || '20', 10);
export const CDC_POLL_INTERVAL_S = parseFloat(__ENV.CDC_POLL_INTERVAL_S || '1');

export const SAGA_POLL_MAX_ATTEMPTS = parseInt(__ENV.SAGA_POLL_MAX_ATTEMPTS || '15', 10);
export const SAGA_POLL_INTERVAL_S = parseFloat(__ENV.SAGA_POLL_INTERVAL_S || '1');

export const DEFAULT_READ_THRESHOLDS = {
  http_req_failed: ['rate<0.01'],
  http_req_duration: ['p(95)<500'],
};
