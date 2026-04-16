using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using PRTracker.Application.Security;
using PRTracker.Api.Realtime;
using PRTracker.Infrastructure.Kafka;
using PRTracker.Infrastructure.Persistence;
using PRTracker.Infrastructure.Persistence.Models;

namespace PRTracker.Api.Controllers;

[ApiController]
[Route("github/webhooks")]
[EnableRateLimiting("webhooks")]
public sealed class GitHubWebhooksController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IKafkaProducer _producer;
    private readonly KafkaOptions _kafka;
    private readonly IConfiguration _config;
    private readonly ILogger<GitHubWebhooksController> _logger;
    private readonly WorkspaceEventBroadcaster _broadcaster;

    public GitHubWebhooksController(
        AppDbContext db,
        IKafkaProducer producer,
        KafkaOptions kafka,
        IConfiguration config,
        ILogger<GitHubWebhooksController> logger,
        WorkspaceEventBroadcaster broadcaster)
    {
        _db = db;
        _producer = producer;
        _kafka = kafka;
        _config = config;
        _logger = logger;
        _broadcaster = broadcaster;
    }

    [HttpPost]
    public async Task<IActionResult> Receive(CancellationToken ct)
    {
        var secret = _config["GitHubApp:WebhookSecret"] ?? "";
        if (string.IsNullOrWhiteSpace(secret))
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { code = "webhooks_not_configured" });
        }

        var deliveryId = Request.Headers["X-GitHub-Delivery"].ToString();
        var eventName = Request.Headers["X-GitHub-Event"].ToString();
        var signature = Request.Headers["X-Hub-Signature-256"].ToString();

        if (string.IsNullOrWhiteSpace(deliveryId) || string.IsNullOrWhiteSpace(eventName) || string.IsNullOrWhiteSpace(signature))
        {
            return BadRequest(new { code = "missing_headers", message = "Missing required webhook headers." });
        }

        byte[] bodyBytes;
        await using (var ms = new MemoryStream())
        {
            await Request.Body.CopyToAsync(ms, ct);
            bodyBytes = ms.ToArray();
        }

        if (!GitHubWebhookSignature.Verify(secret, bodyBytes, signature))
        {
            _logger.LogWarning("Invalid webhook signature. delivery_id={DeliveryId} event={Event}", deliveryId, eventName);
            return Unauthorized(new { code = "invalid_signature", message = "Invalid signature." });
        }

        // Dedupe by delivery id (idempotent webhook receipt).
        var existing = await _db.WebhookDeliveries.AsNoTracking().FirstOrDefaultAsync(x => x.DeliveryId == deliveryId, ct);
        if (existing is not null)
        {
            return Ok(new { status = "duplicate" });
        }

        long? installationId = null;
        long? repositoryId = null;
        string? action = null;

        using (var doc = JsonDocument.Parse(bodyBytes))
        {
            if (doc.RootElement.TryGetProperty("installation", out var inst) && inst.TryGetProperty("id", out var iid))
            {
                installationId = iid.GetInt64();
            }

            if (doc.RootElement.TryGetProperty("repository", out var repo) && repo.TryGetProperty("id", out var rid))
            {
                repositoryId = rid.GetInt64();
            }

            if (doc.RootElement.TryGetProperty("action", out var act) && act.ValueKind == JsonValueKind.String)
            {
                action = act.GetString();
            }
        }

        var receivedAt = DateTimeOffset.UtcNow;
        _db.WebhookDeliveries.Add(new WebhookDelivery
        {
            DeliveryId = deliveryId,
            EventType = eventName,
            InstallationId = installationId,
            RepositoryId = repositoryId,
            ReceivedAt = receivedAt
        });

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (IsDuplicateWebhookDeliveryKey(ex))
        {
            return Ok(new { status = "duplicate" });
        }

        // Best-effort realtime signal: map installation -> workspace and notify.
        if (installationId is not null)
        {
            var workspaceId = await _db.WorkspaceGitHubInstallations
                .AsNoTracking()
                .Where(x => x.InstallationId == installationId.Value)
                .Select(x => x.WorkspaceId)
                .FirstOrDefaultAsync(ct);

            if (workspaceId != Guid.Empty)
            {
                _broadcaster.Publish(workspaceId, "ingestion", JsonSerializer.Serialize(new
                {
                    deliveryId,
                    @event = eventName,
                    installationId,
                    repositoryId
                }));
            }
        }

        var envelope = new KafkaEventEnvelope<GitHubWebhookNormalizedPayload>(
            EventId: deliveryId,
            EventType: $"github.webhook.{eventName}",
            OccurredAt: receivedAt,
            SchemaVersion: 1,
            CorrelationId: deliveryId,
            Subject: new KafkaSubject(installationId, repositoryId),
            Payload: new GitHubWebhookNormalizedPayload(eventName, action)
        );

        var json = JsonSerializer.Serialize(envelope);
        var key = installationId?.ToString() ?? repositoryId?.ToString() ?? deliveryId;

        if (!string.IsNullOrWhiteSpace(_kafka.BootstrapServers))
        {
            await _producer.PublishAsync(
                topic: _kafka.NormalizedEventsTopic,
                key: key,
                value: json,
                headers: new Dictionary<string, string>
                {
                    ["correlation_id"] = deliveryId,
                    ["event_id"] = deliveryId,
                    ["event_type"] = envelope.EventType
                },
                ct);
        }

        return Ok(new { status = "accepted" });
    }

    public sealed record GitHubWebhookNormalizedPayload(string Event, string? Action);

    /// <summary>Concurrent duplicate deliveries race the insert; PK uniqueness is the source of truth.</summary>
    private static bool IsDuplicateWebhookDeliveryKey(DbUpdateException ex)
    {
        for (var inner = ex.InnerException; inner is not null; inner = inner.InnerException)
        {
            if (inner is PostgresException pg
                && pg.SqlState == PostgresErrorCodes.UniqueViolation
                && string.Equals(pg.ConstraintName, "PK_webhook_deliveries", StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }
}

