# Design

## Context

See `proposal.md` for motivation and scope. Currently, `components/TR.HW.ReservationOutboxRelay` and `components/TR.HW.ResTimeout` each contain a single `net10.0` worker project alongside `tests/*.UnitTests`, whereas `components/TR.HW.ResCompensator` (and the other 5 `TR.HW.*` workers) implement a strict 4-layer Clean Architecture split (`Domain`, `Application`, `Infrastructure`, `Worker` + `UnitTests`) with native CQRS Lite (no `MediatR` or `AutoMapper`), `FluentValidation`, parameterized `Dapper`/`Npgsql`, and OpenTelemetry diagnostics.

Existing behavioral contracts in `openspec/specs/reservation-outbox-relay/spec.md` and `openspec/specs/reservation-timeout-worker/spec.md` remain authoritative and unchanged.

## Goals / Non-Goals

**Goals:**
- Align `TR.HW.ReservationOutboxRelay` and `TR.HW.ResTimeout` with the canonical 4-layer Clean Architecture layout used by `TR.HW.ResCompensator`.
- Enforce strict inward dependency rules: `Domain` has zero external NuGet dependencies; `Application` depends only on `Domain` (plus `FluentValidation` and `Microsoft.Extensions.*Abstractions`); `Infrastructure` implements repository/cache/broker ports; `Worker` hosts `BackgroundService`, Kafka consumer loop (for `ResTimeout`), OTel diagnostics, and `Program.cs`.
- Promote domain invariants into rich Domain entities (e.g., `OutboxMessage` retry/backoff/DLQ transitions and `ReservationTimeout` conditional expiration rules).
- Keep unit test coverage >= 80% with AAA (`// Arrange`, `// Act`, `// Assert`) and `FluentAssertions`, and pass `dotnet format --verify-no-changes` and `scripts/ci-audit-architecture.sh`.

**Non-Goals:**
- Changing SQL queries (`FOR UPDATE SKIP LOCKED`, `inbox_messages`), Redis Lua scripts, Kafka topic names, consumer groups (`cg-reservation-timeout`), or retry/backoff behavior.
- Modifying `docker-compose.yml`, `k8s/` manifests, or other microservices.

## Decisions

### 1. Standardized Entrypoint Suffix: `.Worker`
- **Decision:** Name the executable host projects `TR.HW.ReservationOutboxRelay.Worker` and `TR.HW.ResTimeout.Worker`, producing `TR.HW.<Name>.Worker.dll`.
- **Alternatives considered:** `.Relay` / `.Dispatcher`.
- **Rationale:** All 6 peer workers (`Notification`, `Payment`, `Ticketing`, `Refund`, `ResCompensator`, `Repl`) use `.Worker` across `.sln`, `.csproj`, and `Dockerfile` (`ENTRYPOINT ["dotnet", "TR.HW.<Name>.Worker.dll"]`), keeping CI and developer navigation uniform.

### 2. Layer Mapping for `TR.HW.ReservationOutboxRelay`
- **`TR.HW.ReservationOutboxRelay.Domain`**:
  - Rich `OutboxMessage` entity encapsulating state transitions (`MarkAsPublished()`, `RegisterTransientFailure(...)` with exponential backoff calculation, `MarkAsFailed()` when max retries are reached), `OutboxMessageStatus` enum, and `DomainException`.
- **`TR.HW.ReservationOutboxRelay.Application`**:
  - Native CQRS Lite (`ICommand<TResponse>`, `ICommandHandler<TCommand, TResponse>`), Vertical Slice `Features/DispatchOutboxBatch/` (`DispatchOutboxBatchCommand`, `DispatchOutboxBatchCommandHandler`), `OutboxEventEnvelope`, ports `IOutboxRepository` and `IKafkaProducer`, and `DependencyInjection.cs`.
- **`TR.HW.ReservationOutboxRelay.Infrastructure`**:
  - `Persistence/` (`IDbConnectionFactory`, `NpgsqlConnectionFactory`, `OutboxRepository` preserving `FOR UPDATE SKIP LOCKED`), `Messaging/` (`KafkaProducer` with `Acks.All` + DLQ routing), `Configuration/` (`OutboxRelayOptions`, `KafkaProducerOptions`), and `DependencyInjection.cs`.
- **`TR.HW.ReservationOutboxRelay.Worker`**:
  - Thin `Workers/ReservationOutboxRelayWorker.cs` delegating batch dispatch to `ICommandHandler<DispatchOutboxBatchCommand, ...>`, `Diagnostics/TicketReserverDiagnostics.cs`, `DependencyInjection.cs`, `Program.cs`, and `appsettings*.json`.

### 3. Layer Mapping for `TR.HW.ResTimeout`
- **`TR.HW.ResTimeout.Domain`**:
  - Rich `ReservationTimeout` entity/expiration policy enforcing conditional expiration (`AWAITING_PAYMENT` -> `EXPIRED` with `PAYMENT_TIMEOUT`, leaving `PROCESSING_PAYMENT` / `CONFIRMED` intact), `ReservationStatus` enum, and `DomainException`.
- **`TR.HW.ResTimeout.Application`**:
  - Native CQRS Lite, Vertical Slice `Features/ProcessTimeout/` (`ProcessReservationTimeoutCommand`, `ProcessReservationTimeoutCommandHandler`), `OutboxEventEnvelope`, ports `IReservationTimeoutRepository` and `ISeatLockManager`, and `DependencyInjection.cs`.
- **`TR.HW.ResTimeout.Infrastructure`**:
  - `Persistence/` (`IDbConnectionFactory`, `NpgsqlConnectionFactory`, `ReservationTimeoutRepository` preserving `inbox_messages` idempotency), `Caching/` (`SeatLockManager` preserving atomic Redis Lua release), `Configuration/` (`DatabaseOptions`, `RedisOptions`), and `DependencyInjection.cs`.
- **`TR.HW.ResTimeout.Worker`**:
  - `Workers/ReservationTimeoutWorker.cs` (consuming `reservation.v1.hold_created.delayed`, propagating W3C `traceparent`, delegating to `ICommandHandler`, committing offsets manually), `Messaging/` (`IKafkaConsumer`, `KafkaConsumer`), `Configuration/KafkaConsumerOptions.cs`, `Diagnostics/TicketReserverDiagnostics.cs`, `DependencyInjection.cs`, `Program.cs`, and `appsettings*.json`. Remove the orphan template `Worker.cs`.

### 4. Single Change for Both Reservation Workers
- **Decision:** Keep both workers in a single OpenSpec change (`refactor-reservation-workers-clean-arch`).
- **Rationale:** Both belong to `SVC_RESERVA`, share identical architectural patterns (`TR.HW.ResCompensator` template), and have no behavioral spec changes (`skip_specs: true`).

## Risks / Trade-offs

- **[Risk] `Dockerfile` build or `ENTRYPOINT` mismatch after splitting `.csproj` into 4 layers** → Update both `Dockerfile`s to copy all 4 `source/*.csproj` + `tests/*.UnitTests.csproj` before `dotnet restore`, publish `source/TR.HW.<Name>.Worker`, and set `ENTRYPOINT ["dotnet", "TR.HW.<Name>.Worker.dll"]`; verify via `dotnet publish` (and `docker buildx` where available).
- **[Risk] Code coverage dropping below the 80% CI QualityGate during refactoring** → Reorganize tests by layer (`Domain/`, `Application/`, `Infrastructure/`, `Workers/`, `Configuration/`) and add AAA + `FluentAssertions` unit tests for the new Domain entities and Application handlers; verify via `scripts/ci-test-all.sh`.
- **[Risk] Formatting or banned-package violations across newly created `.csproj`/`.cs` files** → Run `dotnet format` on both `.sln` files and verify with `scripts/ci-audit-architecture.sh`.
