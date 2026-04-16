using System.Text;
using Confluent.Kafka;
using Microsoft.Extensions.Logging;

namespace PRTracker.Infrastructure.Kafka;

public sealed class KafkaProducer : IKafkaProducer, IDisposable
{
    private readonly IProducer<string, string> _producer;
    private readonly ILogger<KafkaProducer> _logger;

    public KafkaProducer(KafkaOptions options, ILogger<KafkaProducer> logger)
    {
        _logger = logger;

        _producer = new ProducerBuilder<string, string>(new ProducerConfig
            {
                BootstrapServers = options.BootstrapServers,
                Acks = Acks.All,
                EnableIdempotence = true
            })
            .Build();
    }

    public async Task PublishAsync(string topic, string key, string value, IReadOnlyDictionary<string, string> headers, CancellationToken ct)
    {
        var message = new Message<string, string>
        {
            Key = key,
            Value = value,
            Headers = new Headers()
        };

        foreach (var (k, v) in headers)
        {
            message.Headers.Add(k, Encoding.UTF8.GetBytes(v));
        }

        var delivery = await _producer.ProduceAsync(topic, message, ct);
        _logger.LogInformation("Kafka produced topic={Topic} partition={Partition} offset={Offset}", topic, delivery.Partition.Value, delivery.Offset.Value);
    }

    public void Dispose()
    {
        try
        {
            _producer.Flush(TimeSpan.FromSeconds(5));
        }
        catch
        {
            // ignore
        }

        _producer.Dispose();
    }
}

