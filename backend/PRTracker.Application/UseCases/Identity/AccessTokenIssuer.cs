using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace PRTracker.Application.UseCases.Identity;

public sealed class AccessTokenIssuer
{
    private readonly SessionOptions _options;
    private readonly SigningCredentials _signingCredentials;

    public AccessTokenIssuer(SessionOptions options)
    {
        _options = options;
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.JwtSigningKey));
        _signingCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
    }

    public string Issue(Guid userId, Guid? workspaceId, string? role, string fingerprintHashHex)
    {
        var now = DateTimeOffset.UtcNow;
        var expires = now.Add(_options.AccessTokenTtl);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, userId.ToString("D")),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
            new(JwtRegisteredClaimNames.Iat, now.ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64),
            new(SessionFingerprint.JwtClaimType, fingerprintHashHex)
        };

        if (workspaceId is not null)
        {
            claims.Add(new("workspace_id", workspaceId.Value.ToString("D")));
        }

        if (!string.IsNullOrWhiteSpace(role))
        {
            claims.Add(new(ClaimTypes.Role, role));
        }

        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: now.UtcDateTime,
            expires: expires.UtcDateTime,
            signingCredentials: _signingCredentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}

