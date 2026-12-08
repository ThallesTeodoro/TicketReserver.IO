namespace TR.HW.ResTimeout.Application.Interfaces;

using TR.HW.ResTimeout.Domain.Entities;

public interface IReservationTimeoutRepository
{
    Task<bool> IsMessageProcessedAsync(string messageId, string consumerGroup, CancellationToken ct = default);
    Task<ReservationTimeout?> GetReservationAsync(Guid reservationId, CancellationToken ct = default);
    Task<bool> ExpireReservationAsync(Guid reservationId, string messageId, string consumerGroup, CancellationToken ct = default);
    Task RecordProcessedMessageAsync(string messageId, string consumerGroup, string eventType, CancellationToken ct = default);
}
