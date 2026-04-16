namespace PRTracker.Infrastructure.Persistence.Models;

public sealed class GitHubRepository
{
    public long RepositoryId { get; set; }

    public string FullName { get; set; } = "";
    public string OwnerLogin { get; set; } = "";
    public string Name { get; set; } = "";

    public bool IsPrivate { get; set; }
    public string DefaultBranch { get; set; } = "";

    public int Stars { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

