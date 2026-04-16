namespace PRTracker.Infrastructure.Persistence.Models;

public sealed class ConsumerDedup
{
    public string ConsumerName { get; set; } = "";
    public string EventId { get; set; } = "";

    public DateTimeOffset ProcessedAt { get; set; }
}

