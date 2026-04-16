namespace PRTracker.Api.Bootstrap;

public sealed class DevSeedOptions
{
    public const string SectionName = "DevSeed";

    /// <summary>When true, allows dev bootstrap and dev-only login (must only be used locally).</summary>
    public bool Enabled { get; init; }

    public bool RunMigrations { get; init; } = true;

    public bool RunSeed { get; init; } = true;

    public string UserEmail { get; init; } = "";

    /// <summary>Plaintext dev password from configuration (env / secrets only — never commit).</summary>
    public string UserPassword { get; init; } = "";

    public string WorkspaceName { get; init; } = "";
}
