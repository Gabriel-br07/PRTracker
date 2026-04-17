using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PRTracker.Application.UseCases.Identity;
using PRTracker.Infrastructure.Persistence.Models;

namespace PRTracker.Infrastructure.Persistence;

public sealed class CredentialAuthenticationService : ICredentialAuthentication
{
    private readonly AppDbContext _db;
    private readonly IPasswordHasher<User> _passwordHasher;

    /// <summary>Valid hash used only to approximate verification cost when the user is missing or has no password.</summary>
    private static readonly string DummyPasswordHash;

    private static readonly User DummyUser = new();

    static CredentialAuthenticationService()
    {
        var hasher = new PasswordHasher<User>();
        DummyPasswordHash = hasher.HashPassword(DummyUser, "dummy");
    }

    public CredentialAuthenticationService(AppDbContext db, IPasswordHasher<User> passwordHasher)
    {
        _db = db;
        _passwordHasher = passwordHasher;
    }

    public async Task<UserRecord?> AuthenticateWithPasswordAsync(string email, string password, CancellationToken ct)
    {
        var normalized = (email ?? "").Trim();
        if (normalized.Length == 0 || password.Length == 0)
        {
            return null;
        }

        var user = await _db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Email.ToLower() == normalized.ToLower(), ct);

        if (user is null)
        {
            _ = _passwordHasher.VerifyHashedPassword(DummyUser, DummyPasswordHash, password);
            return null;
        }

        if (string.IsNullOrEmpty(user.PasswordHash))
        {
            _ = _passwordHasher.VerifyHashedPassword(DummyUser, DummyPasswordHash, password);
            return null;
        }

        var result = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password);
        if (result == PasswordVerificationResult.Failed)
        {
            return null;
        }

        return new UserRecord(user.Id, user.Email, user.DisplayName);
    }
}
