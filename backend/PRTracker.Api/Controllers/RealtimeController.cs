using System.Security.Claims;
using System.Threading.Channels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PRTracker.Api.Realtime;
using PRTracker.Infrastructure.Persistence;

namespace PRTracker.Api.Controllers;

[ApiController]
[Route("workspaces/{workspaceId:guid}/events")]
[Authorize]
public sealed class RealtimeController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly WorkspaceEventBroadcaster _broadcaster;
    private readonly ILogger<RealtimeController> _logger;

    public RealtimeController(AppDbContext db, WorkspaceEventBroadcaster broadcaster, ILogger<RealtimeController> logger)
    {
        _db = db;
        _broadcaster = broadcaster;
        _logger = logger;
    }

    [HttpGet]
    public async Task Get([FromRoute] Guid workspaceId, CancellationToken ct)
    {
        var userId = GetUserId();
        var member = await _db.WorkspaceMemberships.AsNoTracking()
            .AnyAsync(m => m.WorkspaceId == workspaceId && m.UserId == userId, ct);
        if (!member)
        {
            Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        Response.Headers.CacheControl = "no-cache";
        Response.Headers.ContentType = "text/event-stream";
        Response.Headers.Connection = "keep-alive";

        var reader = _broadcaster.Subscribe(workspaceId, ct);

        // Initial ping so the client can consider the stream healthy.
        await Response.WriteAsync($": connected\n\n", ct);
        await Response.Body.FlushAsync(ct);

        try
        {
            await PumpSseAsync(reader, ct);
        }
        catch (OperationCanceledException)
        {
            // client disconnected
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "SSE stream ended unexpectedly.");
        }
    }

    /// <summary>
    /// Delivers channel messages immediately while racing <see cref="ChannelReader{T}.WaitToReadAsync(System.Threading.CancellationToken)"/>
    /// against a periodic heartbeat so an idle stream does not block delivery for the heartbeat interval.
    /// </summary>
    private async Task PumpSseAsync(ChannelReader<string> reader, CancellationToken ct)
    {
        var heartbeatInterval = TimeSpan.FromSeconds(15);

        while (!ct.IsCancellationRequested)
        {
            while (reader.TryRead(out var msg))
            {
                await Response.WriteAsync(msg, ct);
                await Response.Body.FlushAsync(ct);
            }

            using var waitCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            var readTask = reader.WaitToReadAsync(waitCts.Token).AsTask();
            var delayTask = Task.Delay(heartbeatInterval, waitCts.Token);

            var winner = await Task.WhenAny(readTask, delayTask);

            if (winner == readTask)
            {
                bool more;
                try
                {
                    more = await readTask.ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    break;
                }

                waitCts.Cancel();
                try
                {
                    await delayTask.ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                }

                if (!more)
                {
                    break;
                }
            }
            else
            {
                waitCts.Cancel();
                try
                {
                    await readTask.ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                }

                if (delayTask.IsCanceled || ct.IsCancellationRequested)
                {
                    break;
                }

                await Response.WriteAsync($": heartbeat\n\n", ct);
                await Response.Body.FlushAsync(ct);
            }
        }
    }

    private Guid GetUserId()
    {
        var sub = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (!Guid.TryParse(sub, out var userId))
        {
            throw new InvalidOperationException("Invalid user id claim.");
        }

        return userId;
    }
}

