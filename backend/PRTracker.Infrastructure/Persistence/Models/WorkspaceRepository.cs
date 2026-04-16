namespace PRTracker.Infrastructure.Persistence.Models;

public sealed class WorkspaceRepository
{
    public Guid WorkspaceId { get; set; }
    public Workspace Workspace { get; set; } = null!;

    public long RepositoryId { get; set; }
    public GitHubRepository Repository { get; set; } = null!;

    public bool Enabled { get; set; } = true;

    public string SyncState { get; set; } = "Idle";

    public DateTimeOffset? LastSyncedAt { get; set; }
}

