using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.IdentityModel.Tokens;

namespace PRTracker.Infrastructure.GitHub;

public sealed class GitHubAppJwtFactory
{
    private readonly GitHubAppOptions _options;

    public GitHubAppJwtFactory(GitHubAppOptions options)
    {
        _options = options;
    }

    public string CreateJwt()
    {
        var now = DateTimeOffset.UtcNow;
        var expires = now.AddMinutes(9);

        using var rsa = RSA.Create();
        rsa.ImportFromPem(_options.PrivateKeyPem);

        var key = new RsaSecurityKey(rsa);
        var creds = new SigningCredentials(key, SecurityAlgorithms.RsaSha256);

        var token = new JwtSecurityToken(
            issuer: _options.AppId,
            audience: null,
            claims: new[]
            {
                new Claim(JwtRegisteredClaimNames.Iat, now.ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64)
            },
            notBefore: now.UtcDateTime,
            expires: expires.UtcDateTime,
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}

