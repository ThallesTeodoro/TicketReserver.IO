namespace TR.HW.ReservationOutboxRelay.Application.Models;

public sealed record OutboxEventEnvelope(
    Guid Id,
    Guid CorrelationId,
    string EventType,
    Guid AggregateId,
    DateTime Timestamp,
    string Payload);
