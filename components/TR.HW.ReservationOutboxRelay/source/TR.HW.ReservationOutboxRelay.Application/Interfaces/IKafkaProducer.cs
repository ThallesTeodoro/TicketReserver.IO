namespace TR.HW.ReservationOutboxRelay.Application.Interfaces;

using TR.HW.ReservationOutboxRelay.Domain.Entities;

public interface IKafkaProducer : IDisposable
{
    Task ProduceAsync(OutboxMessage message, CancellationToken cancellationToken = default);
    Task ProduceToDeadLetterQueueAsync(OutboxMessage message, string reason, CancellationToken cancellationToken = default);
    string ResolveTopic(string eventType);
}
