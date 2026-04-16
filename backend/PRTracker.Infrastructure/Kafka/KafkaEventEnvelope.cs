namespace PRTracker.Infrastructure.Kafka;

public sealed record KafkaEventEnvelope<TPayload>(
    string EventId,
    string EventType,
    DateTimeOffset OccurredAt,
    int SchemaVersion,
    string CorrelationId,
    KafkaSubject Subject,
    TPayload Payload
);

public sealed record KafkaSubject(
    long? InstallationId,
    long? RepositoryId
);

