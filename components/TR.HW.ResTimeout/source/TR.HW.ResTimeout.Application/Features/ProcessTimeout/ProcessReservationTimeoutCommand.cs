namespace TR.HW.ResTimeout.Application.Features.ProcessTimeout;

using TR.HW.ResTimeout.Application.Common.Messaging;

public sealed record ProcessReservationTimeoutCommand(
    Guid ReservationId,
    string MessageId,
    string ConsumerGroup,
    string EventType = "reservation.v1.hold_created.delayed") : ICommand<ProcessReservationTimeoutResult>;

public enum TimeoutProcessingOutcome
{
    AlreadyProcessed = 0,
    ReservationNotFound = 1,
    Expired = 2,
    SkippedNonExpirableStatus = 3
}

public sealed record ProcessReservationTimeoutResult(
    TimeoutProcessingOutcome Outcome,
    int ReleasedSeatsCount = 0);
