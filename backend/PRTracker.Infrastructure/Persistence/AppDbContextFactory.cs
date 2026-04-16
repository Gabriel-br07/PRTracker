using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace PRTracker.Infrastructure.Persistence;

public sealed class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        // Prefer standard ASP.NET Core env var (see Microsoft Learn: ConnectionStrings__Postgres).
        var cs = Environment.GetEnvironmentVariable("ConnectionStrings__Postgres")
                 ?? Environment.GetEnvironmentVariable("PRTRACKER_POSTGRES_CONNECTION")
                 ?? "Host=localhost;Port=5432;Database=prtracker;Username=postgres;Password=postgres";

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(cs)
            .Options;

        return new AppDbContext(options);
    }
}

