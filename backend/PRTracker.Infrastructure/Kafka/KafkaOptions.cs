namespace PRTracker.Infrastructure.Kafka;

public sealed class KafkaOptions
{
    public string BootstrapServers { get; init; } = "";

    public string NormalizedEventsTopic { get; init; } = "github.events.normalized.v1";
    public string DeadLetterTopic { get; init; } = "deadletter.github.events.v1";
}

