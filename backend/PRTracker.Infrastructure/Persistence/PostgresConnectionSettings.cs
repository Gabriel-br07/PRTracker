using Microsoft.Extensions.Configuration;

namespace PRTracker.Infrastructure.Persistence;

/// <summary>
/// Resolves the Postgres connection string from configuration and environment,
/// with the same fallbacks as <see cref="AppDbContextFactory"/> for local Docker.
/// </summary>
public static class PostgresConnectionSettings
{
    /// <summary>Default when no connection string is configured (matches typical local docker-compose Postgres).</summary>
    public const string LocalDockerFallback =
        "Host=localhost;Port=5432;Database=prtracker;Username=postgres;Password=postgres";

    public static string Resolve(IConfiguration config)
    {
        var cs = config.GetConnectionString("Postgres");
        if (!string.IsNullOrWhiteSpace(cs))
            return cs;

        return ResolveFromEnvironmentVariables();
    }

    /// <summary>Used by EF Core design-time tools when no host configuration is built.</summary>
    public static string ResolveForDesignTime() => ResolveFromEnvironmentVariables();

    private static string ResolveFromEnvironmentVariables()
    {
        var cs = Environment.GetEnvironmentVariable("ConnectionStrings__Postgres");
        if (!string.IsNullOrWhiteSpace(cs))
            return cs;

        cs = Environment.GetEnvironmentVariable("PRTRACKER_POSTGRES_CONNECTION");
        if (!string.IsNullOrWhiteSpace(cs))
            return cs;

        return LocalDockerFallback;
    }
}
