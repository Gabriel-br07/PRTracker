using Microsoft.EntityFrameworkCore;
using PRTracker.Application.UseCases.Identity;
using PRTracker.Infrastructure.Persistence.Models;

namespace PRTracker.Infrastructure.Persistence;

public sealed class IdentityStore : IIdentityStore
{
    private readonly AppDbContext _db;

    public IdentityStore(AppDbContext db)
    {
        _db = db;
    }

    public async Task<UserRecord?> FindUserByExternalIdentity(string provider, string providerSubject, CancellationToken ct)
    {
        var identity = await _db.ExternalIdentities
            .AsNoTracking()
            .Where(x => x.Provider == provider && x.ProviderSubject == providerSubject)
            .Select(x => new UserRecord(x.User.Id, x.User.Email, x.User.DisplayName))
            .FirstOrDefaultAsync(ct);

        return identity;
    }

    public async Task<UserRecord> UpsertUserFromExternalIdentity(UpsertExternalIdentityCommand cmd, CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;

        var existing = await _db.ExternalIdentities
            .Include(x => x.User)
            .FirstOrDefaultAsync(x => x.Provider == cmd.Provider && x.ProviderSubject == cmd.ProviderSubject, ct);

        if (existing is not null)
        {
            // Keep user record up to date with latest profile info.
            existing.Email = cmd.Email;
            existing.DisplayName = cmd.DisplayName;

            existing.User.Email = cmd.Email;
            existing.User.DisplayName = cmd.DisplayName;
            existing.User.UpdatedAt = now;

            await _db.SaveChangesAsync(ct);
            return new UserRecord(existing.User.Id, existing.User.Email, existing.User.DisplayName);
        }

        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = cmd.Email,
            DisplayName = cmd.DisplayName,
            CreatedAt = now,
            UpdatedAt = now
        };

        var identity = new ExternalIdentity
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            User = user,
            Provider = cmd.Provider,
            ProviderSubject = cmd.ProviderSubject,
            Email = cmd.Email,
            DisplayName = cmd.DisplayName,
            CreatedAt = now
        };

        _db.Users.Add(user);
        _db.ExternalIdentities.Add(identity);
        await _db.SaveChangesAsync(ct);

        return new UserRecord(user.Id, user.Email, user.DisplayName);
    }

    public async Task<RefreshTokenRecord?> FindRefreshTokenByHash(string tokenHash, CancellationToken ct)
    {
        return await _db.RefreshTokens
            .AsNoTracking()
            .Where(x => x.TokenHash == tokenHash)
            .Select(x => new RefreshTokenRecord(
                x.Id,
                x.UserId,
                x.FamilyId,
                x.TokenHash,
                x.CreatedAt,
                x.ExpiresAt,
                x.RevokedAt,
                x.ReplacedByTokenId
            ))
            .FirstOrDefaultAsync(ct);
    }

    public async Task StoreRefreshToken(RefreshTokenRecord record, CancellationToken ct)
    {
        var entity = new RefreshToken
        {
            Id = record.Id,
            UserId = record.UserId,
            FamilyId = record.FamilyId,
            TokenHash = record.TokenHash,
            CreatedAt = record.CreatedAt,
            ExpiresAt = record.ExpiresAt,
            RevokedAt = record.RevokedAt,
            ReplacedByTokenId = record.ReplacedByTokenId
        };

        _db.RefreshTokens.Add(entity);
        await _db.SaveChangesAsync(ct);
    }

    public async Task RevokeRefreshToken(Guid refreshTokenId, DateTimeOffset revokedAt, Guid? replacedByTokenId, CancellationToken ct)
    {
        var token = await _db.RefreshTokens.FirstOrDefaultAsync(x => x.Id == refreshTokenId, ct);
        if (token is null)
        {
            return;
        }

        token.RevokedAt = revokedAt;
        token.ReplacedByTokenId = replacedByTokenId;
        await _db.SaveChangesAsync(ct);
    }

    public async Task RevokeRefreshTokenFamily(Guid familyId, DateTimeOffset revokedAt, CancellationToken ct)
    {
        var tokens = await _db.RefreshTokens
            .Where(x => x.FamilyId == familyId && x.RevokedAt == null)
            .ToListAsync(ct);

        foreach (var t in tokens)
        {
            t.RevokedAt = revokedAt;
        }

        await _db.SaveChangesAsync(ct);
    }
}

