using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using FluentAssertions;
using PRTracker.Application.UseCases.Identity;

namespace PRTracker.UnitTests.Unit;

public sealed class AccessTokenIssuerTests
{
    [Fact]
    public void Should_issue_jwt_with_user_workspace_and_role_claims_when_provided()
    {
        var options = new SessionOptions
        {
            JwtSigningKey = new string('k', 64),
            RefreshTokenPepper = "pepper",
            Issuer = "test-issuer",
            Audience = "test-audience"
        };
        var issuer = new AccessTokenIssuer(options);
        var userId = Guid.NewGuid();
        var workspaceId = Guid.NewGuid();
        var (_, fpHash) = SessionFingerprint.Generate();

        var token = issuer.Issue(userId, workspaceId, "Admin", fpHash);

        var handler = new JwtSecurityTokenHandler();
        var jwt = handler.ReadJwtToken(token);

        jwt.Issuer.Should().Be("test-issuer");
        jwt.Audiences.Should().Contain("test-audience");
        jwt.Subject.Should().Be(userId.ToString("D"));
        jwt.Claims.Should().Contain(c => c.Type == "workspace_id" && c.Value == workspaceId.ToString("D"));
        jwt.Claims.Should().Contain(c => c.Type == ClaimTypes.Role && c.Value == "Admin");
        jwt.Claims.Should().Contain(c => c.Type == SessionFingerprint.JwtClaimType && c.Value == fpHash);
    }

    [Fact]
    public void Should_issue_jwt_without_workspace_when_null()
    {
        var options = new SessionOptions
        {
            JwtSigningKey = new string('k', 64),
            RefreshTokenPepper = "pepper"
        };
        var issuer = new AccessTokenIssuer(options);
        var userId = Guid.NewGuid();
        var (_, fpHash) = SessionFingerprint.Generate();

        var token = issuer.Issue(userId, workspaceId: null, role: null, fpHash);

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);
        jwt.Claims.Should().NotContain(c => c.Type == "workspace_id");
    }
}
