import http from 'k6/http';
import { check } from 'k6';
import { BASE_URL } from './config.js';

function randomHex(length) {
  const chars = '0123456789abcdef';
  let result = '';
  for (let i = 0; i < length; i++) {
    result += chars[Math.floor(Math.random() * 16)];
  }
  return result;
}

export function generateUuid() {
  const hex = randomHex(32);
  return `${hex.slice(0, 8)}-${hex.slice(8, 12)}-4${hex.slice(13, 16)}-a${hex.slice(17, 20)}-${hex.slice(20, 32)}`;
}

export function generateTraceparent() {
  const traceId = randomHex(32);
  const spanId = randomHex(16);
  return `00-${traceId}-${spanId}-01`;
}

export function buildHeaders(extraHeaders = {}) {
  return Object.assign(
    {
      'Content-Type': 'application/json',
      Accept: 'application/json',
      traceparent: generateTraceparent(),
      'X-Request-ID': generateUuid(),
    },
    extraHeaders
  );
}

export function parseEnvelope(res) {
  try {
    return res.json();
  } catch (_) {
    return null;
  }
}

export function requestJson(method, path, payload = null, params = {}) {
  const url = `${BASE_URL}${path}`;
  const reqParams = {
    headers: buildHeaders(params.headers || {}),
    tags: params.tags || { endpoint: path },
    responseCallback: params.responseCallback,
  };

  const body = payload !== null ? JSON.stringify(payload) : null;
  const res = http.request(method, url, body, reqParams);
  const envelope = parseEnvelope(res);
  return { res, envelope };
}

export function getVenues() {
  return requestJson('GET', '/venues', null, { tags: { endpoint: 'GET /venues' } });
}

export function listEvents(query = 'page=1&pageSize=10') {
  return requestJson('GET', `/events?${query}`, null, { tags: { endpoint: 'GET /events' } });
}

export function createEvent(payload) {
  return requestJson('POST', '/events', payload, { tags: { endpoint: 'POST /events' } });
}

export function changeEventStatus(eventId, status) {
  return requestJson(
    'PATCH',
    `/events/${eventId}/status`,
    { status },
    { tags: { endpoint: 'PATCH /events/{id}/status' } }
  );
}

export function openEventSales(eventId) {
  const published = changeEventStatus(eventId, 'PUBLISHED');
  check(published.res, {
    'event transition to PUBLISHED succeeded': (r) => r.status === 200,
  });

  const salesOpen = changeEventStatus(eventId, 'SALES_OPEN');
  check(salesOpen.res, {
    'event transition to SALES_OPEN succeeded': (r) => r.status === 200,
  });

  return salesOpen;
}

export function searchEvents(eventName) {
  const encoded = encodeURIComponent(eventName);
  return requestJson('GET', `/search?eventName=${encoded}`, null, {
    tags: { endpoint: 'GET /search' },
  });
}

export function holdSeat(payload, allowConflict = false) {
  const responseCallback = allowConflict ? http.expectedStatuses(201, 409) : undefined;
  return requestJson('POST', '/reserva/hold', payload, {
    tags: { endpoint: 'POST /reserva/hold' },
    responseCallback,
  });
}

export function checkoutReservation(payload) {
  return requestJson('POST', '/reserva/checkout', payload, {
    tags: { endpoint: 'POST /reserva/checkout' },
  });
}

export function getReservation(reservationId) {
  return requestJson('GET', `/reserva/${reservationId}`, null, {
    tags: { endpoint: 'GET /reserva/{id}' },
  });
}

export function cancelReservation(reservationId, customerId, reason = 'E2E cancellation test') {
  return requestJson(
    'DELETE',
    `/reserva/${reservationId}`,
    { customerId, reason },
    { tags: { endpoint: 'DELETE /reserva/{id}' } }
  );
}
