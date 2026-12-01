# Design

## Context

See `proposal.md` for motivation. Currently, all 11 components have unit test suites (`314+` tests), and the local stack runs via Docker Compose (`docker-compose.yml` exposing the NGINX API Gateway on port `80`) or Kubernetes (`k8s/overlays/local/`). The `k6` CLI is not installed natively on the developer host, whereas Docker Engine (`28.x`) is available.

## Goals / Non-Goals

**Goals:**
- Provide deterministic, self-contained E2E and concurrency load tests in `tests/e2e-load/` using `k6` ES6 modules.
- Execute tests seamlessly via `grafana/k6` Docker container wrapped in `scripts/test-e2e.sh` and `scripts/test-load.sh`.
- Propagate W3C `traceparent` headers on every HTTP request so load and E2E runs appear as end-to-end distributed traces in Grafana Tempo.
- Keep CI fast and self-contained by linting `scripts/test-*.sh` (`bash -n`) and `tests/e2e-load/**/*.js` without spinning up the full 18-container stack in GitHub Actions runners.

**Non-Goals:**
- Rewriting or modifying existing .NET domain/API logic (unless a genuine bug is surfaced during apply, which would be tracked separately).
- Installing `k6` globally on the host OS.
- Executing full multi-container live E2E suites inside the GitHub Actions CI runner.

## Decisions

### 1. Containerized `grafana/k6` Execution (`--network host`)
- **Decision**: Wrap `docker run --rm -i --network host -v "$PWD/tests/e2e-load:/scripts" grafana/k6:latest run ...` inside `scripts/test-e2e.sh` and `scripts/test-load.sh`.
- **Rationale**: Guarantees identical `k6` version and behavior across developer machines without requiring `apt`/`brew` installation. `--network host` allows hitting `http://localhost:80` (Docker Compose Ingress) or Kubernetes Ingress/port-forward (`BASE_URL=http://localhost:8080`) transparently.
- **Alternative Considered**: Adding a `.NET` NBomber console project. Rejected because `k6` provides native scenario executors (`shared-iterations`, `ramping-vus`, `per-vu-iterations`), built-in SLO `thresholds`, and zero .NET compilation overhead for black-box HTTP testing.

### 2. Modular Script Layout in `tests/e2e-load/`
- **Decision**: Organize tests into:
  - `tests/e2e-load/lib/config.js` (env vars: `BASE_URL`, timeouts, default thresholds)
  - `tests/e2e-load/lib/client.js` (HTTP helpers, `JsonResponse` envelope assertions, W3C `traceparent` generator)
  - `tests/e2e-load/e2e-saga.js` (Full Saga + Cancellation/Re-Hold smoke verification)
  - `tests/e2e-load/load-seat-contention.js` (Thundering Herd single-seat contention test using `per-vu-iterations` + `setup()` to provision a fresh event & seat)
  - `tests/e2e-load/load-catalog-search.js` (Ramping VUs read stress test against `/events`, `/venues`, `/search`)
- **Rationale**: `setup()` creates isolated test data (unique slug, fresh `EventId`/`SeatId`) on every run so tests are idempotent and repeatable without manual DB cleanup.

### 3. Eventual Consistency Polling for Debezium CDC -> ElasticSearch
- **Decision**: Poll `GET /search?eventName=...` with exponential/bounded backoff (e.g., max 20s, interval 1s) during `e2e-saga.js` before asserting search availability.
- **Rationale**: Debezium CDC + `TR.HW.Repl` replication into ElasticSearch is asynchronous; fixed `sleep()` calls are flaky, whereas bounded polling fails fast on success and reports clear timeout diagnostics on failure.

## Risks / Trade-offs

- **Risk**: `load-seat-contention.js` requires a valid `VenueId` seeded in `catalog_events_db`. -> **Mitigation**: `setup()` queries `GET /venues` first and picks an existing venue dynamically; if none exist, fails immediately with a clear message instructing to run migrations/seeds.
- **Risk**: High VU counts on a local laptop may saturate CPU before Redis/Postgres limits. -> **Mitigation**: Parameterize `VUS` and `DURATION` via environment variables with sensible local defaults (e.g., `50` VUs for contention, `20` VUs for read stress).
- **Risk**: `k6` container image pull on first run requires internet access. -> **Mitigation**: Document image requirement in `tests/e2e-load/README.md` and support local `k6` binary fallback if `k6` is already installed on `$PATH`.
