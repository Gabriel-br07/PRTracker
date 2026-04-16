namespace PRTracker.Infrastructure.Persistence.Models;

public sealed class WorkspaceMembership
{
    public Guid WorkspaceId { get; set; }
    public Workspace Workspace { get; set; } = null!;

    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public string Role { get; set; } = "Viewer";

    public DateTimeOffset CreatedAt { get; set; }
}

