using System.Security.Cryptography;
using System.Text;

namespace PRTracker.Application.UseCases.Identity;

/// <summary>
/// OWASP-style token sidejacking mitigation: random value in HttpOnly cookie; SHA-256 of its UTF-8 form in the JWT.
/// See OWASP JSON Web Token cheat sheet (Token Sidejacking).
/// </summary>
public static class SessionFingerprint
{
    public const string JwtClaimType = "fp_hash";

    /// <summary>32 bytes → 64 hex chars (stored in cookie).</summary>
    public const int RandomByteLength = 32;

    public static (string PlainHex, string HashHex) Generate()
    {
        var bytes = new byte[RandomByteLength];
        RandomNumberGenerator.Fill(bytes);
        var plainHex = Convert.ToHexString(bytes).ToLowerInvariant();
        return (plainHex, ComputeHashHex(plainHex));
    }

    public static string ComputeHashHex(string plainHex)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(plainHex));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    /// <summary>Constant-time compare of expected JWT claim vs hash of cookie value.</summary>
    public static bool MatchesCookieToClaim(string? fingerprintPlainHex, string? claimHashHex)
    {
        if (string.IsNullOrWhiteSpace(fingerprintPlainHex) || string.IsNullOrWhiteSpace(claimHashHex))
        {
            return false;
        }

        try
        {
            var expected = ComputeHashHex(fingerprintPlainHex);
            var a = Convert.FromHexString(expected);
            var b = Convert.FromHexString(claimHashHex);
            return a.Length == b.Length && CryptographicOperations.FixedTimeEquals(a, b);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
