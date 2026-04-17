using PRTracker.Application.UseCases.Identity;
using SessionOptions = PRTracker.Application.UseCases.Identity.SessionOptions;

namespace PRTracker.Api.Auth;

public static class SessionCookieExtensions
{
    public static void AppendSessionCookies(
        this HttpResponse response,
        HttpRequest request,
        SessionOptions sessionOptions,
        string accessToken,
        string refreshToken,
        string fingerprintPlainHex)
    {
        var now = DateTimeOffset.UtcNow;
        var secure = request.IsHttps;

        response.Cookies.Append(AuthCookies.AccessTokenCookieName, accessToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = secure,
            SameSite = SameSiteMode.Lax,
            Path = "/",
            Expires = now.Add(sessionOptions.AccessTokenTtl)
        });

        response.Cookies.Append(AuthCookies.FingerprintCookieName, fingerprintPlainHex, new CookieOptions
        {
            HttpOnly = true,
            Secure = secure,
            SameSite = SameSiteMode.Lax,
            Path = "/",
            Expires = now.Add(sessionOptions.AccessTokenTtl)
        });

        response.Cookies.Append(AuthCookies.RefreshTokenCookieName, refreshToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = secure,
            SameSite = SameSiteMode.Lax,
            Path = "/auth",
            Expires = now.Add(sessionOptions.RefreshTokenTtl)
        });

        if (!request.Cookies.ContainsKey(AuthCookies.CsrfCookieName))
        {
            var csrf = Guid.NewGuid().ToString("N");
            response.Cookies.Append(AuthCookies.CsrfCookieName, csrf, new CookieOptions
            {
                HttpOnly = false,
                Secure = secure,
                SameSite = SameSiteMode.Lax,
                Path = "/",
                Expires = now.Add(sessionOptions.RefreshTokenTtl)
            });
        }
    }

    /// <summary>
    /// Allows only same-origin relative paths so the post-login redirect cannot be abused as an open redirect.
    /// </summary>
    public static string NormalizeFrontendReturnPath(string? returnUrl)
    {
        if (string.IsNullOrWhiteSpace(returnUrl))
        {
            return "/";
        }

        if (returnUrl[0] != '/' || returnUrl.StartsWith("//", StringComparison.Ordinal) || returnUrl.Contains('\\'))
        {
            return "/";
        }

        if (returnUrl.AsSpan().IndexOfAny("\r\n\u0000".AsSpan()) >= 0)
        {
            return "/";
        }

        const int maxLen = 2048;
        return returnUrl.Length > maxLen ? "/" : returnUrl;
    }
}
