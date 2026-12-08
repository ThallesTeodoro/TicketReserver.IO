# Tasks

## 1. Refactor `TR.HW.ReservationOutboxRelay` into 4-Layer Clean Architecture

- [x] 1.1 Create `TR.HW.ReservationOutboxRelay.Domain`, `TR.HW.ReservationOutboxRelay.Application`, `TR.HW.ReservationOutboxRelay.Infrastructure`, and `TR.HW.ReservationOutboxRelay.Worker` projects under `components/TR.HW.ReservationOutboxRelay/source/` with strict inward project references (zero external NuGet refs in Domain) and verify `dotnet build` compiles all 4 source projects.
- [x] 1.2 Implement `Domain` (`OutboxMessage` entity with `MarkAsPublished()`, `RegisterTransientFailure(...)` backoff, `MarkAsFailed()`, `OutboxMessageStatus` enum, `DomainException`) and `Application` (native CQRS Lite interfaces, `DispatchOutboxBatchCommand` + handler, `OutboxEventEnvelope`, `IOutboxRepository`, `IKafkaProducer`, `DependencyInjection.cs`); verify `Domain` and `Application` build cleanly.
- [x] 1.3 Migrate `Persistence/` (`FOR UPDATE SKIP LOCKED`), `Messaging/` (`KafkaProducer` with `Acks.All` + DLQ), and `Configuration/` into `Infrastructure`, and migrate `ReservationOutboxRelayWorker`, `TicketReserverDiagnostics`, `Program.cs`, and `appsettings*.json` into `Worker`; remove the legacy single project `source/TR.HW.ReservationOutboxRelay/`, update `TR.HW.ReservationOutboxRelay.sln` (and `.slnx` if present) and `Dockerfile` (`ENTRYPOINT ["dotnet", "TR.HW.ReservationOutboxRelay.Worker.dll"]`), and verify `dotnet build components/TR.HW.ReservationOutboxRelay/TR.HW.ReservationOutboxRelay.sln` succeeds.

## 2. Reorganize & Expand `TR.HW.ReservationOutboxRelay.UnitTests`

- [x] 2.1 Update `TR.HW.ReservationOutboxRelay.UnitTests.csproj` references to the 4 layered projects and organize existing tests under `Infrastructure/`, `Workers/`, and `Configuration/` matching the new namespaces; verify existing tests compile and pass.
- [x] 2.2 Add AAA + `FluentAssertions` unit tests under `Domain/` and `Application/` covering `OutboxMessage` state transitions/backoff/DLQ and `DispatchOutboxBatchCommandHandler`, and verify `dotnet test components/TR.HW.ReservationOutboxRelay/TR.HW.ReservationOutboxRelay.sln --collect:"XPlat Code Coverage"` passes with >= 80% line coverage.

## 3. Refactor `TR.HW.ResTimeout` into 4-Layer Clean Architecture

- [x] 3.1 Create `TR.HW.ResTimeout.Domain`, `TR.HW.ResTimeout.Application`, `TR.HW.ResTimeout.Infrastructure`, and `TR.HW.ResTimeout.Worker` projects under `components/TR.HW.ResTimeout/source/` with strict inward project references (zero external NuGet refs in Domain) and verify `dotnet build` compiles all 4 source projects.
- [x] 3.2 Implement `Domain` (`ReservationTimeout` entity/expiration policy, `ReservationStatus`, `DomainException`) and `Application` (native CQRS Lite interfaces, `ProcessReservationTimeoutCommand` + handler, `OutboxEventEnvelope`, `IReservationTimeoutRepository`, `ISeatLockManager`, `DependencyInjection.cs`); verify `Domain` and `Application` build cleanly.
- [x] 3.3 Migrate `Persistence/` (`inbox_messages` idempotency), `Caching/` (`SeatLockManager` Lua script), `DatabaseOptions`, and `RedisOptions` into `Infrastructure`, and migrate `ReservationTimeoutWorker`, `KafkaConsumer`, `KafkaConsumerOptions`, `TicketReserverDiagnostics`, `Program.cs`, and `appsettings*.json` into `Worker`; remove the legacy single project `source/TR.HW.ResTimeout/` (including orphan `Worker.cs`), update `TR.HW.ResTimeout.sln` (and `.slnx` if present) and `Dockerfile` (`ENTRYPOINT ["dotnet", "TR.HW.ResTimeout.Worker.dll"]`), and verify `dotnet build components/TR.HW.ResTimeout/TR.HW.ResTimeout.sln` succeeds.

## 4. Reorganize & Expand `TR.HW.ResTimeout.UnitTests`

- [x] 4.1 Update `TR.HW.ResTimeout.UnitTests.csproj` references to the 4 layered projects and organize existing tests under `Infrastructure/`, `Workers/`, and `Configuration/` matching the new namespaces; verify existing tests compile and pass.
- [x] 4.2 Add AAA + `FluentAssertions` unit tests under `Domain/` and `Application/` covering `ReservationTimeout` conditional expiration rules and `ProcessReservationTimeoutCommandHandler`, and verify `dotnet test components/TR.HW.ResTimeout/TR.HW.ResTimeout.sln --collect:"XPlat Code Coverage"` passes with >= 80% line coverage.

## 5. Cross-Cutting Governance & Build Verification

- [x] 5.1 Run `dotnet format --verify-no-changes` on both refactored solutions and execute `bash ./scripts/ci-audit-architecture.sh` to confirm zero prohibited packages (`MediatR`, `AutoMapper`), clean formatting, and clean OpenSpec doctor status.
- [x] 5.2 Run `bash ./scripts/ci-test-all.sh ./TestResults` across all 11 solutions and verify `dotnet publish` succeeds for both `TR.HW.ReservationOutboxRelay.Worker` and `TR.HW.ResTimeout.Worker` (plus `docker buildx build` if Docker daemon is available).
