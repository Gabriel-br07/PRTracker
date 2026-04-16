using System.Security.Cryptography;
using System.Text;
using FluentAssertions;
using PRTracker.Application.Security;

namespace PRTracker.UnitTests.Unit;

public sealed class GitHubWebhookSignatureTests
{
    [Fact]
    public void Should_accept_when_hmac_matches_github_format()
    {
        const string secret = "webhook-secret";
        var body = Encoding.UTF8.GetBytes("{\"hello\":\"world\"}");
        var header = ComputeGitHubHeader(secret, body);

        GitHubWebhookSignature.Verify(secret, body, header).Should().BeTrue();
    }

    [Fact]
    public void Should_reject_when_secret_differs()
    {
        var body = Encoding.UTF8.GetBytes("{}");
        var header = ComputeGitHubHeader("a", body);

        GitHubWebhookSignature.Verify("b", body, header).Should().BeFalse();
    }

    [Fact]
    public void Should_reject_when_prefix_is_not_sha256()
    {
        var body = Encoding.UTF8.GetBytes("{}");
        GitHubWebhookSignature.Verify("s", body, "md5=abc").Should().BeFalse();
    }

    [Fact]
    public void Should_reject_when_hex_length_is_not_64()
    {
        var body = Encoding.UTF8.GetBytes("{}");
        GitHubWebhookSignature.Verify("s", body, "sha256=abcd").Should().BeFalse();
    }

    private static string ComputeGitHubHeader(string secret, byte[] body)
    {
        var key = Encoding.UTF8.GetBytes(secret);
        var hash = HMACSHA256.HashData(key, body);
        return "sha256=" + Convert.ToHexString(hash).ToLowerInvariant();
    }
}
