namespace PRTracker.Infrastructure.Persistence.Models;

public sealed class WorkspaceGitHubInstallation
{
    public Guid WorkspaceId { get; set; }
    public Workspace Workspace { get; set; } = null!;

    public long InstallationId { get; set; }
    public GitHubInstallation Installation { get; set; } = null!;

    public DateTimeOffset CreatedAt { get; set; }
}

