using Dapr.Client;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Text.Json;

namespace Kelp.ServiceDefaults.Outbox;

/// <summary>
/// Publishes unsent outbox rows through Dapr pub/sub, oldest first, with the CloudEvent id set to the row id, and
/// marks each one sent. A row whose publish fails stays unsent and is retried on the next poll. Delivery is
/// at-least-once (ADR 0002).
/// </summary>
public class OutboxPublisher<TDbContext> : BackgroundService where TDbContext : DbContext
{
    private const string CloudEventIdMetadataKey = "cloudevent.id";

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly DaprClient _daprClient;
    private readonly TimeProvider _timeProvider;
    private readonly OutboxPublisherOptions _options;
    private readonly ILogger<OutboxPublisher<TDbContext>> _logger;

    public OutboxPublisher(
        IServiceScopeFactory scopeFactory,
        DaprClient daprClient,
        TimeProvider timeProvider,
        IOptions<OutboxPublisherOptions> options,
        ILogger<OutboxPublisher<TDbContext>> logger)
    {
        _scopeFactory = scopeFactory;
        _daprClient = daprClient;
        _timeProvider = timeProvider;
        _options = options.Value;
        _logger = logger;
    }

    /// <summary>
    /// Publishes one batch of unsent rows. It stops at the first failure, so later rows don't overtake it.
    /// </summary>
    public async Task PublishPendingAsync(CancellationToken cancellationToken)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<TDbContext>();

        var pending = await db.Set<OutboxMessage>()
            .TagWith("outbox-poll")
            .Where(m => m.SentAt == null)
            .OrderBy(m => m.CreatedAt)
            .Take(_options.BatchSize)
            .ToListAsync(cancellationToken);

        foreach (var message in pending)
        {
            try
            {
                var payload = JsonElement.Parse(message.Payload);
                var metadata = new Dictionary<string, string> { [CloudEventIdMetadataKey] = message.Id.ToString() };
                await _daprClient.PublishEventAsync(_options.PubSubName, message.Topic, payload, metadata, cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogWarning(ex, "Publishing outbox message {MessageId} to {Topic} failed, so it stays unsent", message.Id, message.Topic);
                return;
            }

            message.MarkSent(_timeProvider.GetUtcNow());
            await db.SaveChangesAsync(cancellationToken);
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled) return;

        using var timer = new PeriodicTimer(_options.PollInterval, _timeProvider);
        do
        {
            try
            {
                await PublishPendingAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Reading the outbox failed");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
