# Proposal

## Why

The TicketReserver.IO platform currently validates individual components through 314+ unit tests with mocks, leaving end-to-end distributed workflows and high-concurrency guarantees untested against the live stack. Before adding further features, we need an automated E2E and load testing suite using `k6` to empirically prove that the Redis distributed Seat Hold prevents overselling under thundering-herd contention, that the full Saga (Catalog -> CDC -> Search -> Hold -> Checkout -> Payment -> Ticketing) completes asynchronously, and that OpenTelemetry/KEDA respond as designed.

## What Changes

- Introduce a modular `k6` testing suite under `tests/e2e-load/` covering:
  - **Smoke & E2E Saga Flow**: Event creation, lifecycle transition to `SALES_OPEN`, ElasticSearch CDC propagation polling, Seat Hold (`POST /reserva/hold`), Checkout (`POST /reserva/checkout`), and reservation status convergence.
  - **Thundering Herd Contention Test**: Concurrent virtual users competing for the exact same `SeatId` to assert mutual exclusion (exactly 1 HTTP `201 Created`, all competing requests rejected with HTTP `409 Conflict` or domain lock error, zero overselling).
  - **Search & Catalog Read Stress Test**: Sustained concurrent read traffic against `/events`, `/venues`, and `/search` with p95 latency and error-rate SLO thresholds.
  - **Cancellation & Hold Release Flow**: Voluntary pre-checkout cancellation (`DELETE /reserva/{id}`) verifying immediate Redis lock release and seat re-acquisition.
- Add portable execution wrappers (`scripts/test-e2e.sh` and `scripts/test-load.sh`) running `grafana/k6` via Docker (zero host installation required) against the NGINX API Gateway (`http://localhost:80` by default or configurable `BASE_URL`).
- Add a lightweight CI syntax & lint check for `tests/e2e-load/**/*.js` and `scripts/test-*.sh` in `.github/workflows/ci.yml`, plus documentation in `PROJECT.md` and `tests/e2e-load/README.md`.

## Capabilities

### New Capabilities
- `infra-e2e-load-testing`: Automated end-to-end Saga verification and k6 high-concurrency load testing suite validating distributed seat locking, search propagation, and SLO thresholds through the API Gateway.

### Modified Capabilities
<!-- None: existing service contracts and specifications remain unchanged. -->

## Impact

- **New Directory**: `tests/e2e-load/` (modular `k6` scripts, shared HTTP/envelope helpers, and scenario README).
- **New Scripts**: `scripts/test-e2e.sh` and `scripts/test-load.sh` for single-command execution via Docker `grafana/k6`.
- **CI Pipeline**: `.github/workflows/ci.yml` gains syntax validation for the new shell scripts and `k6` JavaScript files (without requiring a full live stack in GitHub Actions runners).
- **Documentation**: `PROJECT.md` updated with instructions on running E2E and concurrency load tests.
