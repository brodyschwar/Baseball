using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PlayerService.Infrastructure.Abstractions.Outbox;

namespace PlayerService.Infrastructure.BackgroundServices;

/// <summary>
/// Polls the <c>outbox_messages</c> table on a fixed interval, dispatches each pending
/// message to Kafka via <see cref="IOutboxMessageDispatcher"/>, and stamps
/// <c>processed_at</c> on success.
///
/// A new DI scope is created per poll cycle so scoped services (EF DbContext) are
/// disposed after each batch. Delivery guarantee: at-least-once. If the service crashes
/// after publishing but before marking processed, the message will be re-published on
/// the next cycle — downstream handlers must dedupe on <c>EventId</c>.
/// </summary>
public sealed class OutboxPollingPublisher(
    IServiceScopeFactory _scopeFactory,
    IOptions<OutboxPollingOptions> _options,
    ILogger<OutboxPollingPublisher> _logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation(
            "Outbox polling publisher started (interval={IntervalSeconds}s, batchSize={BatchSize})",
            _options.Value.PollingIntervalSeconds,
            _options.Value.BatchSize);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessBatchAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Unhandled exception during outbox poll cycle");
            }

            try
            {
                await Task.Delay(_options.Value.PollingInterval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }

        _logger.LogInformation("Outbox polling publisher stopped");
    }

    private async Task ProcessBatchAsync(CancellationToken ct)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();

        var poller     = scope.ServiceProvider.GetRequiredService<IOutboxPoller>();
        var dispatcher = scope.ServiceProvider.GetRequiredService<IOutboxMessageDispatcher>();

        await poller.ProcessBatchAsync(_options.Value.BatchSize, async (message, innerCt) =>
        {
            var dispatched = await dispatcher.DispatchAsync(message, innerCt);

            if (dispatched.IsError)
            {
                // Transient failure: poller leaves processed_at null so the row is retried
                // on the next cycle. Permanent failures (e.g. unroutable event types) are
                // dead-lettered inside the dispatcher and return success — they will not
                // reach this branch.
                _logger.LogError(
                    "Failed to dispatch outbox message {MessageId} (eventType={EventType}); " +
                    "leaving unprocessed for retry. Errors: {Errors}",
                    message.Id,
                    message.EventType,
                    string.Join("; ", dispatched.Errors.Select(e => $"{e.Code}: {e.Description}")));
            }

            return dispatched;
        }, ct);
    }
}
