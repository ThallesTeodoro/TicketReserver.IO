namespace TR.HW.ReservationOutboxRelay.Domain.Entities;

using TR.HW.ReservationOutboxRelay.Domain.Enums;
using TR.HW.ReservationOutboxRelay.Domain.Exceptions;

public sealed class OutboxMessage
{
    private OutboxMessage()
    {
    }

    public Guid Id { get; private set; }
    public Guid CorrelationId { get; private set; }
    public string EventType { get; private set; } = string.Empty;
    public string AggregateType { get; private set; } = string.Empty;
    public Guid AggregateId { get; private set; }
    public string Payload { get; private set; } = string.Empty;
    public int DelaySeconds { get; private set; }
    public DateTime DeliverAfter { get; private set; }
    public OutboxMessageStatus Status { get; private set; }
    public int RetryCount { get; private set; }
    public string? ErrorMessage { get; private set; }
    public DateTime? ProcessedAt { get; private set; }
    public DateTime CreatedAt { get; private set; }

    public static OutboxMessage Rehydrate(
        Guid id,
        Guid correlationId,
        string eventType,
        string aggregateType,
        Guid aggregateId,
        string payload,
        int delaySeconds,
        DateTime deliverAfter,
        int status,
        int retryCount,
        string? errorMessage,
        DateTime? processedAt,
        DateTime createdAt)
    {
        if (id == Guid.Empty)
        {
            throw new DomainException("OutboxMessage Id cannot be empty.");
        }

        if (string.IsNullOrWhiteSpace(eventType))
        {
            throw new DomainException("OutboxMessage EventType cannot be empty.");
        }

        if (aggregateId == Guid.Empty)
        {
            throw new DomainException("OutboxMessage AggregateId cannot be empty.");
        }

        return new OutboxMessage
        {
            Id = id,
            CorrelationId = correlationId,
            EventType = eventType,
            AggregateType = aggregateType,
            AggregateId = aggregateId,
            Payload = payload,
            DelaySeconds = delaySeconds,
            DeliverAfter = deliverAfter,
            Status = Enum.IsDefined(typeof(OutboxMessageStatus), status)
                ? (OutboxMessageStatus)status
                : OutboxMessageStatus.Pending,
            RetryCount = retryCount < 0 ? 0 : retryCount,
            ErrorMessage = errorMessage,
            ProcessedAt = processedAt,
            CreatedAt = createdAt
        };
    }

    public bool ShouldDeadLetter(int maxRetries) => RetryCount + 1 >= maxRetries;

    public int CalculateNextDelaySeconds(int retryBaseDelaySeconds) => (RetryCount + 1) * retryBaseDelaySeconds;

    public void MarkAsPublished(DateTime processedAt)
    {
        Status = OutboxMessageStatus.Published;
        ProcessedAt = processedAt;
        ErrorMessage = null;
    }

    public void RegisterTransientFailure(string errorMessage, int nextDelaySeconds, DateTime utcNow)
    {
        RetryCount++;
        Status = OutboxMessageStatus.Pending;
        ErrorMessage = errorMessage;
        DeliverAfter = utcNow.AddSeconds(nextDelaySeconds);
    }

    public void MarkAsFailed(string errorMessage, DateTime processedAt)
    {
        Status = OutboxMessageStatus.Failed;
        ErrorMessage = errorMessage;
        ProcessedAt = processedAt;
    }
}
