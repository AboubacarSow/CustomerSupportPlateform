using ConduitR.Abstractions;
using CustomerSupportPlateform.Domain.DDD;
using CustomerSupportPlateform.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Text.Json;

namespace CustomerSupportPlateform.Infrastructure.Processors;

public class OutboxProcessorOptions
{
    public int BatchSize { get; set; } = 20;
    public TimeSpan PollingInterval { get; set; } = TimeSpan.FromSeconds(10);
    public int MaxAttempts { get; set; } = 5;
    public TimeSpan BaseBackoff { get; set; } = TimeSpan.FromSeconds(30);
}

/// <summary>
/// Batch-polling outbox dispatcher.
/// - Takes a bounded batch of due messages (unprocessed, not dead-lettered, NextAttemptAt reached).
/// - Publishes each message; on success marks it processed, on failure records the error,
///   bumps the attempt counter and schedules an exponential backoff retry, or dead-letters it
///   once the attempt budget is exhausted.
/// - Never lets one poison message block the rest of the batch.
/// </summary>
public class OutBoxMessageProcessor(IServiceScopeFactory scopeFactory, ILogger<OutBoxMessageProcessor> logger,
    IOptions<OutboxProcessorOptions> options) : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory = scopeFactory;
    private readonly ILogger<OutBoxMessageProcessor> _logger = logger;
    private readonly OutboxProcessorOptions _options = options.Value;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var processed = await ProcessBatchAsync(stoppingToken);
                if (processed >= _options.BatchSize)
                    continue; // there may be more to drain, do not wait for the next tick
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Outbox batch processing failed");
            }

            try
            {
                await Task.Delay(_options.PollingInterval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    private async Task<int> ProcessBatchAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        var now = DateTime.UtcNow;

        var batch = await dbContext.OutBoxMessages
            .Where(o => !o.IsProcessed
                        && o.DeadLetteredAt == null
                        && (o.NextAttemptAt == null || o.NextAttemptAt <= now))
            .OrderBy(o => o.OccurredAt)
            .Take(_options.BatchSize)
            .ToListAsync(cancellationToken);

        if (batch.Count == 0)
            return 0;

        foreach (var message in batch)
        {
            try
            {
                var eventType = Type.GetType(message.EventType);
                if (eventType is null)
                    throw new InvalidOperationException($"Could not resolve event type '{message.EventType}'.");

                if (!typeof(IDomainEvent).IsAssignableFrom(eventType))
                    throw new InvalidOperationException($"Type '{eventType.Name}' does not implement IDomainEvent.");

                var payload = JsonSerializer.Deserialize(message.Payload, eventType)
                    ?? throw new InvalidOperationException("Could not deserialize outbox payload.");

                _logger.LogInformation("Publishing event {EventType} with Id {Id} (attempt {Attempt})",
                    eventType.Name, message.Id, message.Attempts + 1);

                await mediator.Publish((dynamic)payload, cancellationToken);

                message.MarkProcessed();
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                var backoff = TimeSpan.FromSeconds(
                    _options.BaseBackoff.TotalSeconds * Math.Pow(2, message.Attempts));

                message.MarkAttemptFailed(ex.Message, _options.MaxAttempts, backoff);

                if (message.DeadLetteredAt is not null)
                    _logger.LogError(ex, "Outbox message {Id} ({EventType}) dead-lettered after {Attempts} attempts",
                        message.Id, message.EventType, message.Attempts);
                else
                    _logger.LogWarning(ex, "Outbox message {Id} ({EventType}) failed, retry #{Attempt} scheduled at {NextAttempt}",
                        message.Id, message.EventType, message.Attempts, message.NextAttemptAt);
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return batch.Count;
    }
}
