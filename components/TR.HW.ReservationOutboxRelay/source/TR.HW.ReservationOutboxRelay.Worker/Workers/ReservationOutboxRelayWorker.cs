namespace TR.HW.ReservationOutboxRelay.Worker.Workers;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TicketReserver.Diagnostics;
using TR.HW.ReservationOutboxRelay.Application.Common.Messaging;
using TR.HW.ReservationOutboxRelay.Application.Features.DispatchOutboxBatch;
using TR.HW.ReservationOutboxRelay.Infrastructure.Configuration;

public class ReservationOutboxRelayWorker(
    IServiceScopeFactory scopeFactory,
    IOptions<OutboxRelayOptions> options,
    ILogger<ReservationOutboxRelayWorker> logger) : BackgroundService
{
    private readonly OutboxRelayOptions _options = options.Value;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation(
            "Iniciando ReservationOutboxRelayWorker (BatchSize: {BatchSize}, Interval: {Interval}ms)...",
            _options.BatchSize, _options.IntervalMilliseconds);

        while (!stoppingToken.IsCancellationRequested)
        {
            var processedCount = 0;
            try
            {
                processedCount = await ProcessBatchAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Erro inesperado no loop principal de despacho do outbox.");
            }

            var delay = processedCount > 0 ? _options.IntervalMilliseconds : _options.EmptyDelayMilliseconds;
            try
            {
                await Task.Delay(delay, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }

        logger.LogInformation("ReservationOutboxRelayWorker finalizado.");
    }

    public async Task<int> ProcessBatchAsync(CancellationToken cancellationToken = default)
    {
        using var scope = scopeFactory.CreateScope();
        var handler = scope.ServiceProvider.GetRequiredService<ICommandHandler<DispatchOutboxBatchCommand, DispatchOutboxBatchResult>>();

        var command = new DispatchOutboxBatchCommand(
            _options.BatchSize,
            _options.MaxRetries,
            _options.RetryBaseDelaySeconds);

        var result = await handler.HandleAsync(command, cancellationToken);
        TicketReserverDiagnostics.UpdateOutboxPendingMessages(result.TotalFetched);

        foreach (var topic in result.DispatchedTopics)
        {
            TicketReserverDiagnostics.RecordSagaEvent(topic, "dispatched");
        }

        return result.TotalFetched;
    }
}
