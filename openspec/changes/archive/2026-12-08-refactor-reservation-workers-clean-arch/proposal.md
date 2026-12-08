# Proposal

## Why

Six of the eight Heavy Workers in TicketReserver.IO (`TR.HW.Notification`, `TR.HW.Payment`, `TR.HW.Ticketing`, `TR.HW.Refund`, `TR.HW.ResCompensator`, and `TR.HW.Repl`) already follow the platform's 4-layer Clean Architecture layout (`Domain`, `Application`, `Infrastructure`, `Worker` + `UnitTests`). Only `TR.HW.ReservationOutboxRelay` and `TR.HW.ResTimeout` remain single-project workers (`source/TR.HW.<Name>/`), creating structural inconsistency, mixing persistence/messaging concerns with host orchestration, and leaving an unused template `Worker.cs` in `TR.HW.ResTimeout`.

## What Changes

- Refactor `components/TR.HW.ReservationOutboxRelay` from a single project into four Clean Architecture layers: `TR.HW.ReservationOutboxRelay.Domain`, `TR.HW.ReservationOutboxRelay.Application`, `TR.HW.ReservationOutboxRelay.Infrastructure`, and `TR.HW.ReservationOutboxRelay.Worker`, plus a reorganized `TR.HW.ReservationOutboxRelay.UnitTests` project.
- Refactor `components/TR.HW.ResTimeout` from a single project into four Clean Architecture layers: `TR.HW.ResTimeout.Domain`, `TR.HW.ResTimeout.Application`, `TR.HW.ResTimeout.Infrastructure`, and `TR.HW.ResTimeout.Worker` (removing the orphan template `Worker.cs`), plus a reorganized `TR.HW.ResTimeout.UnitTests` project.
- Update both solutions (`TR.HW.ReservationOutboxRelay.sln` / `.slnx` and `TR.HW.ResTimeout.sln` / `.slnx`) and both `Dockerfile`s (`COPY` all 4 `.csproj` + `UnitTests.csproj`, publish `source/TR.HW.<Name>.Worker`, `ENTRYPOINT ["dotnet", "TR.HW.<Name>.Worker.dll"]`).
- Preserve 100% of external runtime behavior: Kafka topics, consumer group IDs, SQL queries (`FOR UPDATE SKIP LOCKED`, `inbox_messages`), Redis Lua atomic lock release, W3C distributed tracing, Docker Compose services, and Kubernetes manifests.

## Capabilities

### New Capabilities
<!-- None: pure structural refactor with no new external capabilities (.openspec.yaml sets skip_specs: true). -->

### Modified Capabilities
<!-- None: existing behavioral specifications (reservation-outbox-relay and reservation-timeout-worker) remain unchanged. -->

## Impact

- **Affected components**: `components/TR.HW.ReservationOutboxRelay/**` and `components/TR.HW.ResTimeout/**`.
- **CI & Governance**: Compatible with `.github/workflows/ci.yml` (all 11 solution tests, `dotnet format --verify-no-changes`, `scripts/ci-audit-architecture.sh`, and `docker buildx` verification).
- **Zero impact**: `docker-compose.yml`, `k8s/`, `docs/`, database schemas, Kafka topic topologies, and all other components remain untouched.
