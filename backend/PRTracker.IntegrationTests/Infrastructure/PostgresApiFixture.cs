using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using PRTracker.Infrastructure.Persistence;
using Testcontainers.PostgreSql;

namespace PRTracker.IntegrationTests.Infrastructure;

/// <summary>
/// Spins up PostgreSQL (Testcontainers), runs EF migrations, and hosts the API via <see cref="WebApplicationFactory{TEntryPoint}"/>.
/// If Docker is unavailable, <see cref="InfrastructureSkipReason"/> is set so tests can skip instead of failing the suite.
/// Set <c>PRTRACKER_INTEGRATION_TEST_POSTGRES</c> to a PostgreSQL connection string to bypass Testcontainers.
/// </summary>
public sealed class PostgresApiFixture : IAsyncLifetime
{
    private PostgreSqlContainer? _postgres;

    /// <summary>
    /// When non-null, integration infrastructure could not start (for example Docker not running).
    /// </summary>
    public string? InfrastructureSkipReason { get; private set; }

    public WebApplicationFactory<global::Program>? Factory { get; private set; }
    public HttpClient? Client { get; private set; }

    public async Task InitializeAsync()
    {
        InfrastructureSkipReason = null;
        Factory = null;
        Client = null;
        _postgres = null;

        var overrideConnectionString = Environment.GetEnvironmentVariable("PRTRACKER_INTEGRATION_TEST_POSTGRES");
        if (!string.IsNullOrWhiteSpace(overrideConnectionString))
        {
            await InitializeApplicationHostAsync(overrideConnectionString);
            return;
        }

        try
        {
            _postgres = new PostgreSqlBuilder()
                .WithImage("postgres:16-alpine")
                .Build();

            await _postgres.StartAsync();
            await InitializeApplicationHostAsync(_postgres.GetConnectionString());
        }
        catch (Exception ex) when (IsLikelyDockerConfigurationFailure(ex))
        {
            InfrastructureSkipReason =
                "Docker is not running or Testcontainers cannot reach it. Start Docker Desktop for integration tests, or set environment variable PRTRACKER_INTEGRATION_TEST_POSTGRES to a PostgreSQL connection string.";

            if (_postgres is not null)
            {
                try
                {
                    await _postgres.DisposeAsync();
                }
                catch
                {
                    // Best-effort cleanup when the container never became healthy.
                }

                _postgres = null;
            }
        }
    }

    private static bool IsLikelyDockerConfigurationFailure(Exception ex)
    {
        if (ex is ArgumentException arg && string.Equals(arg.ParamName, "DockerEndpointAuthConfig", StringComparison.Ordinal))
        {
            return true;
        }

        return ex.Message.Contains("Docker is either not running", StringComparison.OrdinalIgnoreCase);
    }

    private async Task InitializeApplicationHostAsync(string connectionString)
    {
        Factory = new WebApplicationFactory<global::Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("IntegrationTesting");
            builder.UseSetting("ConnectionStrings:Postgres", connectionString);
            builder.UseSetting("Session:JwtSigningKey", new string('k', 64));
            builder.UseSetting("Session:RefreshTokenPepper", "integration-pepper");
            builder.UseSetting("Session:Issuer", "prtracker");
            builder.UseSetting("Session:Audience", "prtracker");
            builder.UseSetting("Session:AccessTokenTtl", "00:10:00");
            builder.UseSetting("Session:RefreshTokenTtl", "14.00:00:00");
            builder.UseSetting("Kafka:BootstrapServers", "");
            builder.UseSetting("Kafka:NormalizedEventsTopic", "github.events.normalized.v1");
            builder.UseSetting("Kafka:DeadLetterTopic", "deadletter.github.events.v1");
            builder.UseSetting("GitHubApp:WebhookSecret", "test-webhook-secret");
            builder.UseSetting("Frontend:BaseUrl", "http://localhost:3000");
        });

        Client = Factory.CreateClient();

        await using var scope = Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        Client?.Dispose();
        if (Factory is not null)
        {
            await Factory.DisposeAsync();
        }

        if (_postgres is not null)
        {
            await _postgres.DisposeAsync();
        }
    }
}
