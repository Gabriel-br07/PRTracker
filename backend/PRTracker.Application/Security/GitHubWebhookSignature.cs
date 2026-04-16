using System.Security.Cryptography;
using System.Text;

namespace PRTracker.Application.Security;

/// <summary>
/// Verifies GitHub webhook HMAC signatures (<c>X-Hub-Signature-256</c>).
/// </summary>
public static class GitHubWebhookSignature
{
    public static bool Verify(string secret, byte[] body, string signatureHeader)
    {
        const string prefix = "sha256=";
        if (!signatureHeader.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var providedHex = signatureHeader[prefix.Length..].Trim();
        if (providedHex.Length != 64)
        {
            return false;
        }

        var key = Encoding.UTF8.GetBytes(secret);
        var hash = HMACSHA256.HashData(key, body);
        var expectedHex = Convert.ToHexString(hash).ToLowerInvariant();

        return CryptographicOperations.FixedTimeEquals(
            Encoding.ASCII.GetBytes(expectedHex),
            Encoding.ASCII.GetBytes(providedHex.ToLowerInvariant()));
    }
}
