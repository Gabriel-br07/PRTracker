using DotNetEnv;

namespace PRTracker.Api.Hosting;

/// <summary>
/// Loads repo-root <c>.env</c> then <c>.env.secrets</c> into the process environment so
/// <c>dotnet run</c> from <c>backend/</c> picks up the same variables as Docker Compose (see README).
/// </summary>
internal static class LocalRepoEnvLoader
{
    internal static void LoadIfPresent()
    {
        var root = TryFindRepositoryRoot();
        if (root is null)
            return;

        var env = Path.Combine(root, ".env");
        var secrets = Path.Combine(root, ".env.secrets");
        if (File.Exists(env))
            Env.Load(env);
        if (File.Exists(secrets))
            Env.Load(secrets);
    }

    private static string? TryFindRepositoryRoot()
    {
        var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
        for (var i = 0; i < 16 && dir is not null; i++)
        {
            if (File.Exists(Path.Combine(dir.FullName, "docker-compose.yml")))
                return dir.FullName;
            dir = dir.Parent;
        }

        return null;
    }
}
