namespace TR.HW.ResTimeout.Application.Features.ProcessTimeout;

using Microsoft.Extensions.Logging;
using TR.HW.ResTimeout.Application.Common.Messaging;
using TR.HW.ResTimeout.Application.Interfaces;

public sealed class ProcessReservationTimeoutCommandHandler(
    IReservationTimeoutRepository repository,
    ISeatLockManager seatLockManager,
    ILogger<ProcessReservationTimeoutCommandHandler> logger)
    : ICommandHandler<ProcessReservationTimeoutCommand, ProcessReservationTimeoutResult>
{
    public async Task<ProcessReservationTimeoutResult> HandleAsync(
        ProcessReservationTimeoutCommand command,
        CancellationToken cancellationToken = default)
    {
        if (await repository.IsMessageProcessedAsync(command.MessageId, command.ConsumerGroup, cancellationToken))
        {
            logger.LogInformation(
                "Message {MessageId} already processed for consumer group {GroupId}, skipping",
                command.MessageId,
                command.ConsumerGroup);
            return new ProcessReservationTimeoutResult(TimeoutProcessingOutcome.AlreadyProcessed);
        }

        var reservation = await repository.GetReservationAsync(command.ReservationId, cancellationToken);
        if (reservation is null)
        {
            logger.LogWarning(
                "Reservation {ReservationId} not found in database. Marking inbox message as processed",
                command.ReservationId);
            await repository.RecordProcessedMessageAsync(
                command.MessageId,
                command.ConsumerGroup,
                command.EventType,
                cancellationToken);
            return new ProcessReservationTimeoutResult(TimeoutProcessingOutcome.ReservationNotFound);
        }

        if (!reservation.CanExpire())
        {
            logger.LogInformation(
                "Reservation {ReservationId} is currently '{Status}'. Timeout expiration skipped",
                command.ReservationId,
                reservation.RawStatus);
            await repository.RecordProcessedMessageAsync(
                command.MessageId,
                command.ConsumerGroup,
                command.EventType,
                cancellationToken);
            return new ProcessReservationTimeoutResult(TimeoutProcessingOutcome.SkippedNonExpirableStatus);
        }

        logger.LogInformation("Expiring reservation {ReservationId} due to payment timeout", command.ReservationId);
        var expired = await repository.ExpireReservationAsync(
            command.ReservationId,
            command.MessageId,
            command.ConsumerGroup,
            cancellationToken);

        var releasedCount = 0;
        if (expired)
        {
            reservation.MarkAsExpired();
            var seatIds = reservation.GetDistinctSeatIds();
            if (seatIds.Count > 0)
            {
                releasedCount = await seatLockManager.ReleaseSeatLocksAsync(
                    reservation.EventId,
                    seatIds,
                    reservation.Id,
                    cancellationToken);
            }
        }

        return new ProcessReservationTimeoutResult(
            expired ? TimeoutProcessingOutcome.Expired : TimeoutProcessingOutcome.SkippedNonExpirableStatus,
            releasedCount);
    }
}
