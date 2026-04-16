namespace PRTracker.Infrastructure.GitHub;

public sealed class GitHubAppOptions
{
    public required string AppId { get; init; }
    public required string PrivateKeyPem { get; init; }

    public string ApiBaseUrl { get; init; } = "https://api.github.com";
}

