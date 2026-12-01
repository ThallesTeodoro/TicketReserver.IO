# Tasks

## 1. Shared k6 Utilities and Configuration

- [x] 1.1 Create `tests/e2e-load/lib/config.js` with `BASE_URL`, VU/duration overrides, and default SLO thresholds, verifying valid ES6 module syntax.
- [x] 1.2 Create `tests/e2e-load/lib/client.js` with W3C `traceparent` header generation, `JsonResponse` envelope helpers, and catalog/reservation API helper functions (`getVenues`, `createEvent`, `openEventSales`, `holdSeat`, `checkoutReservation`, `cancelReservation`, `getReservation`, `searchEvents`), verifying syntax and exported symbols.

## 2. E2E Saga and Contention / Stress k6 Scenarios

- [x] 2.1 Implement `tests/e2e-load/e2e-saga.js` covering event creation, `SALES_OPEN` transition, bounded CDC ElasticSearch polling (`GET /search`), seat hold, checkout, reservation status convergence, and voluntary cancellation + re-hold verification.
- [x] 2.2 Implement `tests/e2e-load/load-seat-contention.js` (Thundering Herd) with `setup()` provisioning a unique event/seat and concurrent VUs competing for the same `SeatId`, enforcing custom counters/thresholds (`holds_succeeded == 1`, `holds_conflicted == N - 1`, zero 5xx errors).
- [x] 2.3 Implement `tests/e2e-load/load-catalog-search.js` with `ramping-vus` traffic across `GET /events`, `GET /venues`, and `GET /search`, enforcing p95 latency and error-rate SLO thresholds.

## 3. Portable Execution Wrappers, Documentation, and CI Linting

- [x] 3.1 Create executable `scripts/test-e2e.sh` and `scripts/test-load.sh` supporting local `k6` binary or `grafana/k6` Docker container fallback (`--network host`), and verify shell syntax with `bash -n`.
- [x] 3.2 Create `tests/e2e-load/README.md` and update `PROJECT.md` documenting how to run E2E Saga, Thundering Herd contention, and read stress suites against Docker Compose or Kubernetes.
- [x] 3.3 Update `.github/workflows/ci.yml` (`k8s-kustomize-validation` or lint job) to validate syntax of `scripts/test-*.sh` and `tests/e2e-load/**/*.js` (via `k6 inspect` or syntax check), and validate the full OpenSpec change with `openspec validate setup-e2e-load-tests --strict`.
