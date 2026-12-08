namespace TR.HW.ReservationOutboxRelay.Infrastructure.Persistence;

using TR.HW.ReservationOutboxRelay.Domain.Entities;

public sealed record OutboxMessageRecord(
    Guid Id,
    Guid CorrelationId,
    string EventType,
    string AggregateType,
    Guid AggregateId,
    string Payload,
    int DelaySeconds,
    DateTime DeliverAfter,
    int Status,
    int RetryCount,
    string? ErrorMessage,
    DateTime? ProcessedAt,
    DateTime CreatedAt)
{
    public OutboxMessage ToDomain() => OutboxMessage.Rehydrate(
        Id,
        CorrelationId,
        EventType,
        AggregateType,
        AggregateId,
        Payload,
        DelaySeconds,
        DeliverAfter,
        Status,
        RetryCount,
        ErrorMessage,
        ProcessedAt,
        CreatedAt);
}
