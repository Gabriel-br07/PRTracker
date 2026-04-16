using System.Text.Json;
using Confluent.Kafka;
using Microsoft.EntityFrameworkCore;
using PRTracker.Infrastructure.Kafka;
using PRTracker.Infrastructure.Persistence;
using PRTracker.Infrastructure.Persistence.Models;

namespace PRTracker.Worker;

public sealed class Worker : BackgroundService
{
    private const string ConsumerName = "GithubEventConsumer";

    private readonly ILogger<Worker> _logger;
    private readonly KafkaOptions _kafka;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IKafkaProducer _producer;

    public Worker(
        ILogger<Worker> logger,
        KafkaOptions kafka,
        IServiceScopeFactory scopeFactory,
        IKafkaProducer producer)
    {
        _logger = logger;
        _kafka = kafka;
        _scopeFactory = scopeFactory;
        _producer = producer;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (string.IsNullOrWhiteSpace(_kafka.BootstrapServers))
        {
            _logger.LogWarning("Kafka is not configured. Worker will idle.");
            await Task.Delay(Timeout.Infinite, stoppingToken);
            return;
        }

        var config = new ConsumerConfig
        {
            BootstrapServers = _kafka.BootstrapServers,
            GroupId = "prtracker.github.events.v1",
            AutoOffsetReset = AutoOffsetReset.Earliest,
            EnableAutoCommit = false
        };

        using var consumer = new ConsumerBuilder<string, string>(config).Build();
        consumer.Subscribe(_kafka.NormalizedEventsTopic);

        _logger.LogInformation("Kafka consumer started. topic={Topic}", _kafka.NormalizedEventsTopic);

        while (!stoppingToken.IsCancellationRequested)
        {
            ConsumeResult<string, string>? msg = null;
            try
            {
                msg = consumer.Consume(stoppingToken);
                if (msg is null)
                {
                    continue;
                }

                var eventId = GetHeader(msg.Message.Headers, "event_id") ?? ExtractEventId(msg.Message.Value) ?? Guid.NewGuid().ToString("N");
                var correlationId = GetHeader(msg.Message.Headers, "correlation_id") ?? eventId;

                using var scope = _scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

                var already = await db.ConsumerDedups.AsNoTracking()
                    .AnyAsync(x => x.ConsumerName == ConsumerName && x.EventId == eventId, stoppingToken);

                if (already)
                {
                    consumer.Commit(msg);
                    continue;
                }

                // Placeholder for real processing (upserts + projections). MVP: just record dedupe.
                db.ConsumerDedups.Add(new ConsumerDedup
                {
                    ConsumerName = ConsumerName,
                    EventId = eventId,
                    ProcessedAt = DateTimeOffset.UtcNow
                });
                await db.SaveChangesAsync(stoppingToken);

                _logger.LogInformation("Processed event. event_id={EventId} correlation_id={CorrelationId}", eventId, correlationId);
                consumer.Commit(msg);
            }
            catch (ConsumeException ex)
            {
                _logger.LogError(ex, "Kafka consume error.");
                await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unhandled consumer error. Will send to DLQ if possible.");

                if (msg is not null)
                {
                    await TrySendToDlq(msg, ex, stoppingToken);
                    consumer.Commit(msg);
                }
            }
        }
    }

    private async Task TrySendToDlq(ConsumeResult<string, string> msg, Exception ex, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(_kafka.DeadLetterTopic))
        {
            return;
        }

        var eventId = GetHeader(msg.Message.Headers, "event_id") ?? ExtractEventId(msg.Message.Value) ?? Guid.NewGuid().ToString("N");
        var correlationId = GetHeader(msg.Message.Headers, "correlation_id") ?? eventId;

        var payload = JsonSerializer.Serialize(new
        {
            eventId,
            correlationId,
            error = ex.GetType().Name,
            message = ex.Message,
            topic = msg.Topic,
            partition = msg.Partition.Value,
            offset = msg.Offset.Value,
            value = msg.Message.Value
        });

        await _producer.PublishAsync(
            topic: _kafka.DeadLetterTopic,
            key: msg.Message.Key ?? eventId,
            value: payload,
            headers: new Dictionary<string, string>
            {
                ["event_id"] = eventId,
                ["correlation_id"] = correlationId,
                ["dlq_reason"] = "unhandled_exception"
            },
            ct);
    }

    private static string? ExtractEventId(string value)
    {
        try
        {
            using var doc = JsonDocument.Parse(value);
            return doc.RootElement.TryGetProperty("EventId", out var id) ? id.GetString() : null;
        }
        catch
        {
            return null;
        }
    }

    private static string? GetHeader(Headers? headers, string key)
    {
        if (headers is null)
        {
            return null;
        }

        if (headers.TryGetLastBytes(key, out var bytes) && bytes is not null)
        {
            return System.Text.Encoding.UTF8.GetString(bytes);
        }

        return null;
    }
}
