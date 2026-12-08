namespace TR.HW.ReservationOutboxRelay.Application.Features.DispatchOutboxBatch;

using Microsoft.Extensions.Logging;
using TR.HW.ReservationOutboxRelay.Application.Common.Messaging;
using TR.HW.ReservationOutboxRelay.Application.Interfaces;
using TR.HW.ReservationOutboxRelay.Domain.Entities;

public sealed class DispatchOutboxBatchCommandHandler(
    IOutboxRepository outboxRepository,
    IKafkaProducer kafkaProducer,
    ILogger<DispatchOutboxBatchCommandHandler> logger)
    : ICommandHandler<DispatchOutboxBatchCommand, DispatchOutboxBatchResult>
{
    public async Task<DispatchOutboxBatchResult> HandleAsync(
        DispatchOutboxBatchCommand command,
        CancellationToken cancellationToken = default)
    {
        var messages = await outboxRepository.GetPendingBatchAsync(command.BatchSize, cancellationToken);
        if (messages.Count == 0)
        {
            return new DispatchOutboxBatchResult(0, 0, 0, 0, []);
        }

        logger.LogDebug("Encontradas {Count} mensagens pendentes no outbox para despacho.", messages.Count);

        var publishedCount = 0;
        var retriedCount = 0;
        var deadLetteredCount = 0;
        var dispatchedTopics = new List<string>();

        foreach (var message in messages)
        {
            var outcome = await DispatchSingleAsync(message, command, cancellationToken);
            switch (outcome.Status)
            {
                case DispatchOutcomeStatus.Published:
                    publishedCount++;
                    if (outcome.Topic is not null)
                    {
                        dispatchedTopics.Add(outcome.Topic);
                    }
                    break;
                case DispatchOutcomeStatus.Retried:
                    retriedCount++;
                    break;
                case DispatchOutcomeStatus.DeadLettered:
                    deadLetteredCount++;
                    break;
            }
        }

        return new DispatchOutboxBatchResult(
            messages.Count,
            publishedCount,
            retriedCount,
            deadLetteredCount,
            dispatchedTopics.AsReadOnly());
    }

    private async Task<(DispatchOutcomeStatus Status, string? Topic)> DispatchSingleAsync(
        OutboxMessage message,
        DispatchOutboxBatchCommand command,
        CancellationToken cancellationToken)
    {
        try
        {
            await kafkaProducer.ProduceAsync(message, cancellationToken);
            var processedAt = DateTime.UtcNow;
            message.MarkAsPublished(processedAt);
            await outboxRepository.MarkAsPublishedAsync(message.Id, processedAt, cancellationToken);

            var topic = kafkaProducer.ResolveTopic(message.EventType);
            logger.LogInformation("Mensagem {MessageId} publicada no Kafka e marcada como PUBLISHED.", message.Id);
            return (DispatchOutcomeStatus.Published, topic);
        }
        catch (Exception ex)
        {
            logger.LogWarning(
                ex,
                "Falha ao despachar mensagem {MessageId}. Tentativa atual: {RetryCount}",
                message.Id,
                message.RetryCount);

            if (message.ShouldDeadLetter(command.MaxRetries))
            {
                logger.LogError(
                    "Mensagem {MessageId} excedeu o limite de {MaxRetries} retentativas. Encaminhando para DLQ e marcando como FAILED.",
                    message.Id,
                    command.MaxRetries);

                try
                {
                    await kafkaProducer.ProduceToDeadLetterQueueAsync(message, ex.Message, cancellationToken);
                }
                catch (Exception dlqEx)
                {
                    logger.LogCritical(dlqEx, "Falha ao encaminhar mensagem {MessageId} para a DLQ.", message.Id);
                }

                var failedAt = DateTime.UtcNow;
                message.MarkAsFailed(ex.Message, failedAt);
                await outboxRepository.MarkAsFailedAsync(message.Id, ex.Message, failedAt, cancellationToken);
                return (DispatchOutcomeStatus.DeadLettered, null);
            }

            var nextDelaySeconds = message.CalculateNextDelaySeconds(command.RetryBaseDelaySeconds);
            message.RegisterTransientFailure(ex.Message, nextDelaySeconds, DateTime.UtcNow);
            await outboxRepository.IncrementRetryAsync(message.Id, ex.Message, nextDelaySeconds, cancellationToken);
            return (DispatchOutcomeStatus.Retried, null);
        }
    }

    private enum DispatchOutcomeStatus
    {
        Published,
        Retried,
        DeadLettered
    }
}
