using System.Collections.Concurrent;
using FluentAssertions;
using PRTracker.Application.UseCases.Identity;

namespace PRTracker.UnitTests.Unit;

public sealed class SessionServiceTests
{
    [Fact]
    public async Task Should_rotate_refresh_token_and_reject_reuse_when_rotated()
    {
        var options = new SessionOptions
        {
            JwtSigningKey = new string('k', 64),
            RefreshTokenPepper = "pepper",
            AccessTokenTtl = TimeSpan.FromMinutes(10),
            RefreshTokenTtl = TimeSpan.FromDays(14)
        };

        var store = new InMemoryIdentityStore();
        var issuer = new AccessTokenIssuer(options);
        var service = new SessionService(options, issuer, store);

        var (_, _, rt1, _) = await service.CreateSessionFromExternalIdentity(
            new UpsertExternalIdentityCommand("google", "sub", "a@b.com", "A"),
            CancellationToken.None);

        var (at2, rt2, _) = await service.RotateRefreshToken(rt1, CancellationToken.None);

        at2.Should().NotBeNullOrWhiteSpace();
        rt2.Should().NotBe(rt1);

        Func<Task> reuse = () => service.RotateRefreshToken(rt1, CancellationToken.None);
        await reuse.Should().ThrowAsync<InvalidOperationException>();
    }

    private sealed class InMemoryIdentityStore : IIdentityStore
    {
        private readonly ConcurrentDictionary<(string provider, string sub), UserRecord> _users = new();
        private readonly ConcurrentDictionary<string, RefreshTokenRecord> _tokensByHash = new();
        private readonly ConcurrentDictionary<Guid, List<Guid>> _familyIndex = new();

        public Task<UserRecord?> FindUserByExternalIdentity(string provider, string providerSubject, CancellationToken ct)
        {
            _users.TryGetValue((provider, providerSubject), out var user);
            return Task.FromResult<UserRecord?>(user);
        }

        public Task<UserRecord> UpsertUserFromExternalIdentity(UpsertExternalIdentityCommand cmd, CancellationToken ct)
        {
            var user = _users.GetOrAdd((cmd.Provider, cmd.ProviderSubject), _ => new UserRecord(Guid.NewGuid(), cmd.Email, cmd.DisplayName));
            return Task.FromResult(user);
        }

        public Task<RefreshTokenRecord?> FindRefreshTokenByHash(string tokenHash, CancellationToken ct)
        {
            _tokensByHash.TryGetValue(tokenHash, out var token);
            return Task.FromResult<RefreshTokenRecord?>(token);
        }

        public Task StoreRefreshToken(RefreshTokenRecord record, CancellationToken ct)
        {
            _tokensByHash[record.TokenHash] = record;
            _familyIndex.AddOrUpdate(record.FamilyId, _ => new List<Guid> { record.Id }, (_, list) =>
            {
                list.Add(record.Id);
                return list;
            });
            return Task.CompletedTask;
        }

        public Task RevokeRefreshToken(Guid refreshTokenId, DateTimeOffset revokedAt, Guid? replacedByTokenId, CancellationToken ct)
        {
            foreach (var key in _tokensByHash.Keys)
            {
                if (_tokensByHash.TryGetValue(key, out var token) && token.Id == refreshTokenId)
                {
                    _tokensByHash[key] = token with { RevokedAt = revokedAt, ReplacedByTokenId = replacedByTokenId };
                    break;
                }
            }
            return Task.CompletedTask;
        }

        public Task RevokeRefreshTokenFamily(Guid familyId, DateTimeOffset revokedAt, CancellationToken ct)
        {
            foreach (var key in _tokensByHash.Keys)
            {
                if (_tokensByHash.TryGetValue(key, out var token) && token.FamilyId == familyId)
                {
                    _tokensByHash[key] = token with { RevokedAt = revokedAt };
                }
            }
            return Task.CompletedTask;
        }
    }
}
