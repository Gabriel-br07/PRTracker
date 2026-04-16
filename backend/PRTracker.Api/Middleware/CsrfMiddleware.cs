using System.Security.Cryptography;
using PRTracker.Api.Auth;

namespace PRTracker.Api.Middleware;

public sealed class CsrfMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<CsrfMiddleware> _logger;

    public CsrfMiddleware(RequestDelegate next, ILogger<CsrfMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task Invoke(HttpContext context)
    {
        if (HttpMethods.IsGet(context.Request.Method) ||
            HttpMethods.IsHead(context.Request.Method) ||
            HttpMethods.IsOptions(context.Request.Method))
        {
            await _next(context);
            return;
        }

        // Webhook endpoint uses signature verification (not cookies).
        if (context.Request.Path.StartsWithSegments("/github/webhooks"))
        {
            await _next(context);
            return;
        }

        var hasCookieAuth =
            context.Request.Cookies.ContainsKey(AuthCookies.AccessTokenCookieName) ||
            context.Request.Cookies.ContainsKey(AuthCookies.RefreshTokenCookieName);

        if (!hasCookieAuth)
        {
            await _next(context);
            return;
        }

        var csrfCookie = context.Request.Cookies.TryGetValue(AuthCookies.CsrfCookieName, out var c) ? c : null;
        var csrfHeader = context.Request.Headers.TryGetValue(AuthCookies.CsrfHeaderName, out var h) ? h.ToString() : null;

        if (string.IsNullOrWhiteSpace(csrfCookie) || string.IsNullOrWhiteSpace(csrfHeader) ||
            !CryptographicOperations.FixedTimeEquals(
                System.Text.Encoding.UTF8.GetBytes(csrfCookie),
                System.Text.Encoding.UTF8.GetBytes(csrfHeader)))
        {
            _logger.LogWarning("CSRF validation failed for {Method} {Path}", context.Request.Method, context.Request.Path);
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsJsonAsync(new { code = "csrf_failed", message = "CSRF validation failed." });
            return;
        }

        await _next(context);
    }
}

