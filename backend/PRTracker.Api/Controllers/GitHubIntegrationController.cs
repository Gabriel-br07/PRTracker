using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using PRTracker.Infrastructure.GitHub;
using PRTracker.Infrastructure.Persistence;
using PRTracker.Infrastructure.Persistence.Models;

namespace PRTracker.Api.Controllers;

[ApiController]
[Route("")]
public sealed class GitHubIntegrationController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IConfiguration _config;
    private readonly GitHubInstallationRepositoriesClient _reposClient;

    public GitHubIntegrationController(AppDbContext db, IConfiguration config, GitHubInstallationRepositoriesClient reposClient)
    {
        _db = db;
        _config = config;
        _reposClient = reposClient;
    }

    [HttpPost("workspaces/{workspaceId:guid}/github/installation-intent")]
    [Authorize]
    public async Task<IActionResult> CreateInstallationIntent([FromRoute] Guid workspaceId, CancellationToken ct)
    {
        var userId = GetUserId();

        var membership = await _db.WorkspaceMemberships
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.WorkspaceId == workspaceId && x.UserId == userId, ct);

        if (membership is null)
        {
            return NotFound(new { code = "workspace_not_found", message = "Workspace not found." });
        }

        if (membership.Role is not ("Owner" or "Manager"))
        {
            return Forbid();
        }

        var now = DateTimeOffset.UtcNow;
        var nonce = Guid.NewGuid().ToString("N");

        var intent = new GitHubInstallationIntent
        {
            Id = Guid.NewGuid(),
            WorkspaceId = workspaceId,
            Nonce = nonce,
            CreatedAt = now,
            ExpiresAt = now.AddMinutes(15)
        };

        _db.GitHubInstallationIntents.Add(intent);
        await _db.SaveChangesAsync(ct);

        var slug = _config["GitHubApp:Slug"] ?? "";
        var url = string.IsNullOrWhiteSpace(slug)
            ? null
            : $"https://github.com/apps/{slug}/installations/new?state={nonce}";

        return Ok(new { nonce, installUrl = url });
    }

    [HttpGet("workspaces/{workspaceId:guid}/github/repos")]
    [Authorize]
    public async Task<IActionResult> ListAccessibleRepos([FromRoute] Guid workspaceId, CancellationToken ct)
    {
        var userId = GetUserId();

        var membership = await _db.WorkspaceMemberships
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.WorkspaceId == workspaceId && x.UserId == userId, ct);
        if (membership is null)
        {
            return NotFound(new { code = "workspace_not_found", message = "Workspace not found." });
        }

        var map = await _db.WorkspaceGitHubInstallations
            .AsNoTracking()
            .Where(x => x.WorkspaceId == workspaceId)
            .Select(x => x.InstallationId)
            .FirstOrDefaultAsync(ct);
        if (map <= 0)
        {
            return Ok(Array.Empty<object>());
        }

        var repos = await _reposClient.ListRepos(map, ct);
        return Ok(repos.Select(r => new
        {
            repositoryId = r.RepositoryId,
            fullName = r.FullName,
            name = r.Name,
            ownerLogin = r.OwnerLogin,
            isPrivate = r.IsPrivate,
            defaultBranch = r.DefaultBranch,
            stars = r.Stars
        }));
    }

    public sealed record SetTrackedReposRequest(long[] RepositoryIds);

    [HttpPut("workspaces/{workspaceId:guid}/repos")]
    [Authorize]
    public async Task<IActionResult> SetTrackedRepos([FromRoute] Guid workspaceId, [FromBody] SetTrackedReposRequest req, CancellationToken ct)
    {
        var userId = GetUserId();

        var membership = await _db.WorkspaceMemberships
            .FirstOrDefaultAsync(x => x.WorkspaceId == workspaceId && x.UserId == userId, ct);
        if (membership is null)
        {
            return NotFound(new { code = "workspace_not_found", message = "Workspace not found." });
        }

        if (membership.Role is not ("Owner" or "Manager"))
        {
            return Forbid();
        }

        var desired = (req.RepositoryIds ?? Array.Empty<long>()).Where(x => x > 0).Distinct().ToHashSet();

        var installationId = await _db.WorkspaceGitHubInstallations
            .AsNoTracking()
            .Where(x => x.WorkspaceId == workspaceId)
            .Select(x => x.InstallationId)
            .FirstOrDefaultAsync(ct);

        Dictionary<long, GitHubInstallationRepositoriesClient.InstallationRepo> accessibleById = new();
        if (installationId > 0)
        {
            foreach (var r in await _reposClient.ListRepos(installationId, ct))
            {
                accessibleById[r.RepositoryId] = r;
            }
        }

        if (desired.Count > 0 && installationId <= 0)
        {
            return BadRequest(new
            {
                code = "github_not_connected",
                message = "Connect a GitHub App installation before tracking repositories."
            });
        }

        var existing = await _db.WorkspaceRepositories
            .Where(x => x.WorkspaceId == workspaceId)
            .ToListAsync(ct);

        foreach (var row in existing)
        {
            row.Enabled = desired.Contains(row.RepositoryId);
        }

        var existingIds = existing.Select(x => x.RepositoryId).ToHashSet();
        var now = DateTimeOffset.UtcNow;

        foreach (var repoId in desired.Where(id => !existingIds.Contains(id)))
        {
            if (!accessibleById.TryGetValue(repoId, out var meta))
            {
                return BadRequest(new
                {
                    code = "repo_not_accessible",
                    message = "One or more repositories are not accessible for this workspace installation."
                });
            }

            await UpsertGitHubRepositoryAsync(_db, meta, now, ct);

            _db.WorkspaceRepositories.Add(new WorkspaceRepository
            {
                WorkspaceId = workspaceId,
                RepositoryId = repoId,
                Enabled = true,
                SyncState = "Requested",
                LastSyncedAt = null
            });
        }

        await _db.SaveChangesAsync(ct);

        return Ok(new
        {
            workspaceId,
            tracked = desired.ToArray()
        });
    }

    [HttpPost("workspaces/{workspaceId:guid}/repos/{repoId:long}/sync")]
    [Authorize]
    public async Task<IActionResult> TriggerRepoSync([FromRoute] Guid workspaceId, [FromRoute] long repoId, CancellationToken ct)
    {
        var userId = GetUserId();

        var membership = await _db.WorkspaceMemberships
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.WorkspaceId == workspaceId && x.UserId == userId, ct);
        if (membership is null)
        {
            return NotFound(new { code = "workspace_not_found", message = "Workspace not found." });
        }

        if (membership.Role is not ("Owner" or "Manager"))
        {
            return Forbid();
        }

        var row = await _db.WorkspaceRepositories.FirstOrDefaultAsync(x => x.WorkspaceId == workspaceId && x.RepositoryId == repoId, ct);
        if (row is null)
        {
            return NotFound(new { code = "repo_not_tracked", message = "Repository not tracked." });
        }

        row.SyncState = "Requested";
        await _db.SaveChangesAsync(ct);

        // Event publication to Kafka happens in the eventing module (next todo).
        return Accepted(new { status = "requested" });
    }

    [HttpGet("github/install/callback")]
    public async Task<IActionResult> InstallCallback(
        [FromQuery(Name = "installation_id")] long installationId,
        [FromQuery(Name = "state")] string? state,
        CancellationToken ct)
    {
        if (installationId <= 0 || string.IsNullOrWhiteSpace(state))
        {
            return BadRequest(new { code = "invalid_install_callback", message = "Invalid installation callback." });
        }

        var now = DateTimeOffset.UtcNow;

        var intent = await _db.GitHubInstallationIntents
            .FirstOrDefaultAsync(x => x.Nonce == state, ct);

        if (intent is null || intent.ExpiresAt <= now)
        {
            return BadRequest(new { code = "invalid_install_state", message = "Invalid or expired installation state." });
        }

        // Ensure an installation can belong to only one workspace in MVP.
        var existingMap = await _db.WorkspaceGitHubInstallations
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.InstallationId == installationId, ct);
        if (existingMap is not null && existingMap.WorkspaceId != intent.WorkspaceId)
        {
            return Conflict(new { code = "installation_already_mapped", message = "Installation already mapped." });
        }

        var installation = await _db.GitHubInstallations.FirstOrDefaultAsync(x => x.InstallationId == installationId, ct);
        if (installation is null)
        {
            installation = new GitHubInstallation
            {
                InstallationId = installationId,
                AccountType = "",
                AccountId = 0,
                Login = "",
                CreatedAt = now
            };
            _db.GitHubInstallations.Add(installation);
        }

        var map = await _db.WorkspaceGitHubInstallations.FirstOrDefaultAsync(
            x => x.WorkspaceId == intent.WorkspaceId && x.InstallationId == installationId, ct);
        if (map is null)
        {
            _db.WorkspaceGitHubInstallations.Add(new WorkspaceGitHubInstallation
            {
                WorkspaceId = intent.WorkspaceId,
                InstallationId = installationId,
                CreatedAt = now
            });
        }

        _db.GitHubInstallationIntents.Remove(intent);
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (IsInstallationMappingUniqueViolation(ex))
        {
            return Conflict(new { code = "installation_already_mapped", message = "Installation already mapped." });
        }

        var frontend = _config["Frontend:BaseUrl"] ?? "http://localhost:3000";
        return Redirect(frontend.TrimEnd('/') + "/app/repos");
    }

    private static async Task UpsertGitHubRepositoryAsync(
        AppDbContext db,
        GitHubInstallationRepositoriesClient.InstallationRepo meta,
        DateTimeOffset now,
        CancellationToken ct)
    {
        var row = await db.GitHubRepositories.FindAsync([meta.RepositoryId], ct);
        if (row is null)
        {
            db.GitHubRepositories.Add(new GitHubRepository
            {
                RepositoryId = meta.RepositoryId,
                FullName = meta.FullName,
                OwnerLogin = meta.OwnerLogin,
                Name = meta.Name,
                IsPrivate = meta.IsPrivate,
                DefaultBranch = meta.DefaultBranch,
                Stars = meta.Stars,
                CreatedAt = now,
                UpdatedAt = now
            });
        }
        else
        {
            row.FullName = meta.FullName;
            row.OwnerLogin = meta.OwnerLogin;
            row.Name = meta.Name;
            row.IsPrivate = meta.IsPrivate;
            row.DefaultBranch = meta.DefaultBranch;
            row.Stars = meta.Stars;
            row.UpdatedAt = now;
        }
    }

    private static bool IsInstallationMappingUniqueViolation(DbUpdateException ex)
    {
        for (var inner = ex.InnerException; inner is not null; inner = inner.InnerException)
        {
            if (inner is PostgresException pg
                && pg.SqlState == PostgresErrorCodes.UniqueViolation
                && string.Equals(
                    pg.ConstraintName,
                    "IX_workspace_github_installations_InstallationId",
                    StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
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

