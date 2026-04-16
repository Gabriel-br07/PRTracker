using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PRTracker.Infrastructure.Persistence;
using PRTracker.Infrastructure.Persistence.Models;

namespace PRTracker.Api.Bootstrap;

public sealed class DevSeedRunner
{
    private readonly AppDbContext _db;
    private readonly DevSeedOptions _options;
    private readonly ILogger<DevSeedRunner> _logger;

    public DevSeedRunner(AppDbContext db, IOptions<DevSeedOptions> options, ILogger<DevSeedRunner> logger)
    {
        _db = db;
        _options = options.Value;
        _logger = logger;
    }

    public async Task RunAsync(CancellationToken ct)
    {
        var email = (_options.UserEmail ?? "").Trim();
        var workspaceName = (_options.WorkspaceName ?? "").Trim();

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(workspaceName))
        {
            throw new InvalidOperationException("DevSeed:UserEmail and DevSeed:WorkspaceName must be set for seeding.");
        }

        await using var tx = await _db.Database.BeginTransactionAsync(ct);

        var now = DateTimeOffset.UtcNow;

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email, ct);
        if (user is null)
        {
            user = new User
            {
                Id = Guid.NewGuid(),
                Email = email,
                DisplayName = "Dev User",
                CreatedAt = now,
                UpdatedAt = now
            };
            _db.Users.Add(user);
            await _db.SaveChangesAsync(ct);
            _logger.LogInformation("Dev seed: created user {Email}", email);
        }
        else
        {
            _logger.LogInformation("Dev seed: user already exists {Email}", email);
        }

        var workspace = await _db.Workspaces.FirstOrDefaultAsync(w => w.Name == workspaceName, ct);
        if (workspace is null)
        {
            workspace = new Workspace
            {
                Id = Guid.NewGuid(),
                Name = workspaceName,
                CreatedAt = now
            };
            _db.Workspaces.Add(workspace);
            await _db.SaveChangesAsync(ct);
            _logger.LogInformation("Dev seed: created workspace {Name}", workspaceName);
        }
        else
        {
            _logger.LogInformation("Dev seed: workspace already exists {Name}", workspaceName);
        }

        var membershipExists = await _db.WorkspaceMemberships
            .AnyAsync(m => m.WorkspaceId == workspace.Id && m.UserId == user.Id, ct);

        if (!membershipExists)
        {
            _db.WorkspaceMemberships.Add(new WorkspaceMembership
            {
                WorkspaceId = workspace.Id,
                UserId = user.Id,
                Role = "Owner",
                CreatedAt = now
            });
            await _db.SaveChangesAsync(ct);
            _logger.LogInformation("Dev seed: added Owner membership for user to workspace.");
        }
        else
        {
            _logger.LogInformation("Dev seed: membership already exists.");
        }

        await tx.CommitAsync(ct);
    }
}
