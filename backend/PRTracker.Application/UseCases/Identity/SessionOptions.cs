namespace PRTracker.Application.UseCases.Identity;

public sealed class SessionOptions
{
    public required string JwtSigningKey { get; init; }
    public required string RefreshTokenPepper { get; init; }

    public TimeSpan AccessTokenTtl { get; init; } = TimeSpan.FromMinutes(10);

    public TimeSpan RefreshTokenTtl { get; init; } = TimeSpan.FromDays(14);

    public string Issuer { get; init; } = "prtracker";

    public string Audience { get; init; } = "prtracker";
}

