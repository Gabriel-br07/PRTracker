namespace PRTracker.Application.UseCases.Identity;

public sealed class SessionService
{
    private readonly SessionOptions _options;
    private readonly AccessTokenIssuer _accessTokenIssuer;
    private readonly IIdentityStore _store;

    public SessionService(SessionOptions options, AccessTokenIssuer accessTokenIssuer, IIdentityStore store)
    {
        _options = options;
        _accessTokenIssuer = accessTokenIssuer;
        _store = store;
    }

    public async Task<(UserRecord user, string accessToken, string refreshToken, string fingerprintPlainHex)>
        CreateSessionFromExternalIdentity(
        UpsertExternalIdentityCommand cmd,
        CancellationToken ct)
    {
        var user = await _store.UpsertUserFromExternalIdentity(cmd, ct);

        var refreshTokenPlain = RefreshTokenCrypto.GenerateToken();
        var refreshTokenHash = RefreshTokenCrypto.HashToken(refreshTokenPlain, _options.RefreshTokenPepper);
        var now = DateTimeOffset.UtcNow;

        var record = new RefreshTokenRecord(
            Id: Guid.NewGuid(),
            UserId: user.UserId,
            FamilyId: Guid.NewGuid(),
            TokenHash: refreshTokenHash,
            CreatedAt: now,
            ExpiresAt: now.Add(_options.RefreshTokenTtl),
            RevokedAt: null,
            ReplacedByTokenId: null
        );

        await _store.StoreRefreshToken(record, ct);

        var (fingerprintPlainHex, fpHash) = SessionFingerprint.Generate();
        var accessToken = _accessTokenIssuer.Issue(user.UserId, workspaceId: null, role: null, fpHash);
        return (user, accessToken, refreshTokenPlain, fingerprintPlainHex);
    }

    /// <summary>
    /// Issues a new session (access + refresh tokens) for an existing user (e.g. dev login).
    /// </summary>
    public async Task<(string accessToken, string refreshToken, string fingerprintPlainHex)> CreateSessionForExistingUserAsync(
        UserRecord user,
        CancellationToken ct)
    {
        var refreshTokenPlain = RefreshTokenCrypto.GenerateToken();
        var refreshTokenHash = RefreshTokenCrypto.HashToken(refreshTokenPlain, _options.RefreshTokenPepper);
        var now = DateTimeOffset.UtcNow;

        var record = new RefreshTokenRecord(
            Id: Guid.NewGuid(),
            UserId: user.UserId,
            FamilyId: Guid.NewGuid(),
            TokenHash: refreshTokenHash,
            CreatedAt: now,
            ExpiresAt: now.Add(_options.RefreshTokenTtl),
            RevokedAt: null,
            ReplacedByTokenId: null
        );

        await _store.StoreRefreshToken(record, ct);

        var (fingerprintPlainHex, fpHash) = SessionFingerprint.Generate();
        var accessToken = _accessTokenIssuer.Issue(user.UserId, workspaceId: null, role: null, fpHash);
        return (accessToken, refreshTokenPlain, fingerprintPlainHex);
    }

    public async Task<(string accessToken, string refreshToken, string fingerprintPlainHex)> RotateRefreshToken(
        string refreshTokenPlain,
        CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;
        var providedHash = RefreshTokenCrypto.HashToken(refreshTokenPlain, _options.RefreshTokenPepper);

        var existing = await _store.FindRefreshTokenByHash(providedHash, ct);
        if (existing is null)
        {
            // Unknown token. Do not leak details.
            throw new InvalidOperationException("Invalid refresh token.");
        }

        if (existing.RevokedAt is not null || existing.ExpiresAt <= now)
        {
            // Reuse/expired token: revoke the family (reuse detection).
            await _store.RevokeRefreshTokenFamily(existing.FamilyId, now, ct);
            throw new InvalidOperationException("Invalid refresh token.");
        }

        var newPlain = RefreshTokenCrypto.GenerateToken();
        var newHash = RefreshTokenCrypto.HashToken(newPlain, _options.RefreshTokenPepper);
        var newId = Guid.NewGuid();

        var replacement = new RefreshTokenRecord(
            Id: newId,
            UserId: existing.UserId,
            FamilyId: existing.FamilyId,
            TokenHash: newHash,
            CreatedAt: now,
            ExpiresAt: now.Add(_options.RefreshTokenTtl),
            RevokedAt: null,
            ReplacedByTokenId: null
        );

        await _store.StoreRefreshToken(replacement, ct);
        await _store.RevokeRefreshToken(existing.Id, now, replacedByTokenId: newId, ct);

        var (fingerprintPlainHex, fpHash) = SessionFingerprint.Generate();
        var accessToken = _accessTokenIssuer.Issue(existing.UserId, workspaceId: null, role: null, fpHash);
        return (accessToken, newPlain, fingerprintPlainHex);
    }
}

