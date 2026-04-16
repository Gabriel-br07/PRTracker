namespace PRTracker.Infrastructure.Persistence.Models;

public sealed class Workspace
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
}

