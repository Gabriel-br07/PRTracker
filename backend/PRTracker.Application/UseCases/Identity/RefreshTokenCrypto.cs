using System.Security.Cryptography;
using System.Text;

namespace PRTracker.Application.UseCases.Identity;

public static class RefreshTokenCrypto
{
    public static string GenerateToken()
    {
        // 32 bytes -> 43 chars base64url without padding
        var bytes = RandomNumberGenerator.GetBytes(32);
        return Base64UrlEncode(bytes);
    }

    public static string HashToken(string token, string pepper)
    {
        var key = Encoding.UTF8.GetBytes(pepper);
        var data = Encoding.UTF8.GetBytes(token);
        var hash = HMACSHA256.HashData(key, data);
        return Base64UrlEncode(hash);
    }

    public static bool Verify(string token, string pepper, string expectedHash)
    {
        var expected = Base64UrlDecode(expectedHash);
        var actual = HMACSHA256.HashData(Encoding.UTF8.GetBytes(pepper), Encoding.UTF8.GetBytes(token));
        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }

    private static string Base64UrlEncode(byte[] bytes)
    {
        return Convert.ToBase64String(bytes)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    private static byte[] Base64UrlDecode(string value)
    {
        var padded = value.Replace('-', '+').Replace('_', '/');
        switch (padded.Length % 4)
        {
            case 2:
                padded += "==";
                break;
            case 3:
                padded += "=";
                break;
        }

        return Convert.FromBase64String(padded);
    }
}

