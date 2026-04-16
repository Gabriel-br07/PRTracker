namespace PRTracker.Application.UseCases.Identity;

public interface IIdentityStore
{
    Task<UserRecord?> FindUserByExternalIdentity(string provider, string providerSubject, CancellationToken ct);
    Task<UserRecord> UpsertUserFromExternalIdentity(UpsertExternalIdentityCommand cmd, CancellationToken ct);

    Task<RefreshTokenRecord?> FindRefreshTokenByHash(string tokenHash, CancellationToken ct);
    Task StoreRefreshToken(RefreshTokenRecord record, CancellationToken ct);
    Task RevokeRefreshToken(Guid refreshTokenId, DateTimeOffset revokedAt, Guid? replacedByTokenId, CancellationToken ct);
    Task RevokeRefreshTokenFamily(Guid familyId, DateTimeOffset revokedAt, CancellationToken ct);
}

public sealed record UserRecord(Guid UserId, string Email, string DisplayName);

public sealed record UpsertExternalIdentityCommand(
    string Provider,
    string ProviderSubject,
    string Email,
    string DisplayName
);

public sealed record RefreshTokenRecord(
    Guid Id,
    Guid UserId,
    Guid FamilyId,
    string TokenHash,
    DateTimeOffset CreatedAt,
    DateTimeOffset ExpiresAt,
    DateTimeOffset? RevokedAt,
    Guid? ReplacedByTokenId
);

