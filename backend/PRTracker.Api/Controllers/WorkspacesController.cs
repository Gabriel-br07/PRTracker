using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PRTracker.Infrastructure.Persistence;
using PRTracker.Infrastructure.Persistence.Models;

namespace PRTracker.Api.Controllers;

[ApiController]
[Route("workspaces")]
[Authorize]
public sealed class WorkspacesController : ControllerBase
{
    private readonly AppDbContext _db;

    public WorkspacesController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        var userId = GetUserId();

        var items = await _db.WorkspaceMemberships
            .AsNoTracking()
            .Where(m => m.UserId == userId)
            .Select(m => new
            {
                id = m.WorkspaceId,
                name = m.Workspace.Name,
                role = m.Role
            })
            .ToListAsync(ct);

        return Ok(items);
    }

    public sealed record CreateWorkspaceRequest(string Name);

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateWorkspaceRequest req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.Name) || req.Name.Length > 200)
        {
            return BadRequest(new { code = "invalid_workspace_name", message = "Invalid workspace name." });
        }

        var now = DateTimeOffset.UtcNow;
        var userId = GetUserId();

        var ws = new Workspace
        {
            Id = Guid.NewGuid(),
            Name = req.Name.Trim(),
            CreatedAt = now
        };

        var membership = new WorkspaceMembership
        {
            WorkspaceId = ws.Id,
            Workspace = ws,
            UserId = userId,
            Role = "Owner",
            CreatedAt = now
        };

        _db.Workspaces.Add(ws);
        _db.WorkspaceMemberships.Add(membership);
        await _db.SaveChangesAsync(ct);

        return Ok(new { id = ws.Id, name = ws.Name, role = membership.Role });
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

