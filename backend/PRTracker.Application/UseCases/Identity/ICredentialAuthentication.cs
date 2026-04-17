namespace PRTracker.Application.UseCases.Identity;

/// <summary>Validates email/password against stored hashes (PBKDF2 via ASP.NET Identity PasswordHasher).</summary>
public interface ICredentialAuthentication
{
    /// <summary>Returns a user when credentials match; otherwise null (including unknown email and OAuth-only users).</summary>
    Task<UserRecord?> AuthenticateWithPasswordAsync(string email, string password, CancellationToken ct);
}
