namespace PRTracker.Infrastructure.Persistence.Models;

public sealed class ExternalIdentity
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public string Provider { get; set; } = "";

    public string ProviderSubject { get; set; } = "";

    public string Email { get; set; } = "";

    public string DisplayName { get; set; } = "";

    public DateTimeOffset CreatedAt { get; set; }
}

