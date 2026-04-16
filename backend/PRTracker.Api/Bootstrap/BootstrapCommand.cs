using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PRTracker.Infrastructure.Persistence;

namespace PRTracker.Api.Bootstrap;

public static class BootstrapCommand
{
    /// <summary>Runs migrations and/or dev seed then exits. Intended for local Development only.</summary>
    public static async Task<int> RunAsync(WebApplication app, CancellationToken ct = default)
    {
        var env = app.Environment;
        if (!env.IsDevelopment())
        {
            await Console.Error.WriteLineAsync("bootstrap is only allowed when ASPNETCORE_ENVIRONMENT=Development.");
            return 1;
        }

        var devSeed = app.Services.GetRequiredService<IOptions<DevSeedOptions>>().Value;
        if (!devSeed.Enabled)
        {
            await Console.Error.WriteLineAsync("DevSeed:Enabled is false. Set DevSeed__Enabled=true (local only) to run bootstrap.");
            return 1;
        }

        await using var scope = app.Services.CreateAsyncScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<AppDbContext>();
        var loggerFactory = sp.GetRequiredService<ILoggerFactory>();
        var log = loggerFactory.CreateLogger("Bootstrap");

        try
        {
            if (devSeed.RunMigrations)
            {
                log.LogInformation("Applying EF Core migrations...");
                await db.Database.MigrateAsync(ct);
                log.LogInformation("Migrations applied.");
            }

            if (devSeed.RunSeed)
            {
                log.LogInformation("Running dev seed...");
                var runner = sp.GetRequiredService<DevSeedRunner>();
                await runner.RunAsync(ct);
                log.LogInformation("Dev seed complete.");
            }

            return 0;
        }
        catch (Exception ex)
        {
            log.LogError(ex, "Bootstrap failed.");
            return 1;
        }
    }
}
