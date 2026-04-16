namespace PRTracker.Infrastructure.Persistence.Models;

public sealed class GitHubInstallation
{
    public long InstallationId { get; set; }

    public string AccountType { get; set; } = "";
    public long AccountId { get; set; }
    public string Login { get; set; } = "";

    public DateTimeOffset CreatedAt { get; set; }
}

