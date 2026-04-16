namespace PRTracker.Infrastructure.Kafka;

public interface IKafkaProducer
{
    Task PublishAsync(string topic, string key, string value, IReadOnlyDictionary<string, string> headers, CancellationToken ct);
}

