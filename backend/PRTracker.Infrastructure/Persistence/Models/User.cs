namespace PRTracker.Infrastructure.Persistence.Models;

public sealed class User
{
    public Guid Id { get; set; }

    public string Email { get; set; } = "";

    public string DisplayName { get; set; } = "";

    /// <summary>ASP.NET Identity PasswordHasher payload; null when the user has not set a password (OAuth-only).</summary>
    public string? PasswordHash { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}

