using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PRTracker.Application.UseCases.Identity;
using PRTracker.Infrastructure.Kafka;
using PRTracker.Infrastructure.GitHub;
using PRTracker.Infrastructure.Persistence;

namespace PRTracker.Infrastructure;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddPrTrackerPersistence(this IServiceCollection services, IConfiguration config)
    {
        var cs = config.GetConnectionString("Postgres");
        if (string.IsNullOrWhiteSpace(cs))
        {
            throw new InvalidOperationException("Missing connection string 'Postgres'.");
        }

        services.AddDbContext<AppDbContext>(options => options.UseNpgsql(cs));
        services.AddScoped<IIdentityStore, IdentityStore>();

        return services;
    }

    public static IServiceCollection AddPrTrackerGitHubApp(this IServiceCollection services, IConfiguration config)
    {
        services.AddMemoryCache();

        services.Configure<GitHubAppOptions>(config.GetSection("GitHubApp"));
        services.AddSingleton(sp => sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<GitHubAppOptions>>().Value);
        services.AddSingleton<GitHubAppJwtFactory>();
        services.AddHttpClient<GitHubInstallationTokenProvider>();
        services.AddHttpClient<GitHubInstallationRepositoriesClient>();

        return services;
    }

    public static IServiceCollection AddPrTrackerKafka(this IServiceCollection services, IConfiguration config)
    {
        services.Configure<KafkaOptions>(config.GetSection("Kafka"));
        services.AddSingleton(sp => sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<KafkaOptions>>().Value);
        services.AddSingleton<IKafkaProducer, KafkaProducer>();
        return services;
    }
}

