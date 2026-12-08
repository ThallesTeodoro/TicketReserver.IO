namespace TR.HW.ReservationOutboxRelay.Application.Features.DispatchOutboxBatch;

using TR.HW.ReservationOutboxRelay.Application.Common.Messaging;

public sealed record DispatchOutboxBatchCommand(
    int BatchSize,
    int MaxRetries,
    int RetryBaseDelaySeconds) : ICommand<DispatchOutboxBatchResult>;

public sealed record DispatchOutboxBatchResult(
    int TotalFetched,
    int PublishedCount,
    int RetriedCount,
    int DeadLetteredCount,
    IReadOnlyList<string> DispatchedTopics);
