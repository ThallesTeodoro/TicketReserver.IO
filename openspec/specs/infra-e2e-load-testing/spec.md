# infra-e2e-load-testing Specification

## Purpose
Provides an automated end-to-end Saga verification and k6 load testing suite that validates distributed seat locking, CDC search propagation, checkout orchestration, and latency SLOs against the live API Gateway.

## Requirements

### Requirement: End-to-End Ticket Purchase Saga Verification
The system SHALL provide an automated E2E test script executing the complete ticket purchase flow through the API Gateway (`GET /venues`, `POST /events`, `PATCH /events/{id}/status`, `GET /search`, `POST /reserva/hold`, `POST /reserva/checkout`, and `GET /reserva/{id}`), asserting HTTP response envelopes and eventual status convergence.

#### Scenario: Successful end-to-end purchase lifecycle
- **WHEN** the E2E suite executes against a healthy running stack
- **THEN** an event is created and opened for sales, replicated to search within the polling timeout, held, checked out, and verified without unhandled errors

### Requirement: Thundering Herd Seat Contention Validation
The system SHALL provide a high-concurrency k6 contention test where multiple virtual users simultaneously attempt `POST /reserva/hold` for the exact same `SeatId` and `EventId`, asserting mutual exclusion with zero overselling.

#### Scenario: Concurrent hold requests on a single seat
- **WHEN** N virtual users concurrently request `POST /reserva/hold` for the same seat
- **THEN** exactly 1 request succeeds with HTTP `201 Created` and all remaining N-1 requests fail gracefully with HTTP `409 Conflict`

### Requirement: Voluntary Hold Cancellation and Re-Acquisition Verification
The system SHALL verify that cancelling a pending reservation via `DELETE /reserva/{id}` releases the distributed Redis lock and allows another customer to acquire the same seat immediately afterward.

#### Scenario: Cancel pending hold and re-hold seat
- **WHEN** a customer holds a seat, cancels via `DELETE /reserva/{id}`, and a second customer requests `POST /reserva/hold` for that same seat
- **THEN** the cancellation returns success and the second hold succeeds with HTTP `201 Created`

### Requirement: Read Catalog and Search Stress SLO Enforcement
The system SHALL provide a sustained read-load k6 scenario targeting `/events`, `/venues`, and `/search` with configurable virtual users and duration, enforcing p95 latency and HTTP error-rate thresholds.

#### Scenario: Sustained catalog and search read traffic
- **WHEN** the read stress test runs under configured virtual users and duration
- **THEN** k6 verifies that 95th percentile response time and failed request rate remain within defined SLO thresholds

### Requirement: Portable Containerized Test Execution and Script Validation
The system SHALL provide wrapper scripts (`scripts/test-e2e.sh` and `scripts/test-load.sh`) that execute `k6` via Docker (`grafana/k6`) without requiring host binary installation, and SHALL validate script syntax in the CI pipeline.

#### Scenario: Running E2E or load tests via wrapper script
- **WHEN** a developer runs `./scripts/test-e2e.sh` or `./scripts/test-load.sh` against a target `BASE_URL`
- **THEN** Docker runs the `grafana/k6` container with W3C `traceparent` headers and exits non-zero if any check or threshold fails
