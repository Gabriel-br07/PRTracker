namespace PRTracker.Infrastructure.Persistence.Models;

public sealed class WebhookDelivery
{
    public string DeliveryId { get; set; } = "";

    public string EventType { get; set; } = "";
    public long? InstallationId { get; set; }
    public long? RepositoryId { get; set; }

    public DateTimeOffset ReceivedAt { get; set; }
}

