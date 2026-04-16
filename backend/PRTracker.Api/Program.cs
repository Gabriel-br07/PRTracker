using PRTracker.Api.Auth;
using PRTracker.Api.Bootstrap;
using PRTracker.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOptions<DevSeedOptions>()
    .Bind(builder.Configuration.GetSection(DevSeedOptions.SectionName));
builder.Services.AddScoped<DevSeedRunner>();

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.AddPolicy("auth", context =>
    {
        var key = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return System.Threading.RateLimiting.RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: key,
            factory: _ => new System.Threading.RateLimiting.FixedWindowRateLimiterOptions
            {
                PermitLimit = 30,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            });
    });

    options.AddPolicy("webhooks", context =>
    {
        var key = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return System.Threading.RateLimiting.RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: key,
            factory: _ => new System.Threading.RateLimiting.FixedWindowRateLimiterOptions
            {
                PermitLimit = 120,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            });
    });
});

builder.Services.AddPrTrackerPersistence(builder.Configuration);
builder.Services.AddPrTrackerGitHubApp(builder.Configuration);
builder.Services.AddPrTrackerKafka(builder.Configuration);
builder.Services.AddPrTrackerAuth(builder.Configuration);
builder.Services.AddSingleton<PRTracker.Api.Realtime.WorkspaceEventBroadcaster>();

if (args.Length > 0 && string.Equals(args[0], "bootstrap", StringComparison.OrdinalIgnoreCase))
{
    await using var bootstrapApp = builder.Build();
    var exitCode = await BootstrapCommand.RunAsync(bootstrapApp);
    Environment.Exit(exitCode);
    return;
}

var app = builder.Build();

app.UseMiddleware<PRTracker.Api.Middleware.CorrelationIdMiddleware>();
app.UseMiddleware<PRTracker.Api.Middleware.ApiExceptionMiddleware>();
app.UseMiddleware<PRTracker.Api.Middleware.CsrfMiddleware>();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.MapGet("/healthz", () => Results.Ok(new { status = "ok" }))
    .WithName("Healthz")
    .WithOpenApi();

app.Run();
