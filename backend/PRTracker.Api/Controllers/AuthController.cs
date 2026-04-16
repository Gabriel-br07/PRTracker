using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using PRTracker.Api.Auth;
using PRTracker.Application.UseCases.Identity;
using SessionOptions = PRTracker.Application.UseCases.Identity.SessionOptions;

namespace PRTracker.Api.Controllers;

[ApiController]
[Route("auth")]
public sealed class AuthController : ControllerBase
{
    private readonly SessionService _sessionService;
    private readonly SessionOptions _sessionOptions;
    private readonly IIdentityStore _identityStore;
    private readonly IConfiguration _config;

    public AuthController(
        SessionService sessionService,
        IOptions<SessionOptions> sessionOptions,
        IIdentityStore identityStore,
        IConfiguration config)
    {
        _sessionService = sessionService;
        _sessionOptions = sessionOptions.Value;
        _identityStore = identityStore;
        _config = config;
    }

    [HttpGet("login/google")]
    public IActionResult LoginGoogle([FromQuery] string? returnUrl = null)
    {
        var props = new AuthenticationProperties
        {
            RedirectUri = Url.ActionLink(nameof(CompleteGoogle), values: new { returnUrl }) ?? "/auth/complete/google"
        };
        return Challenge(props, "Google");
    }

    [HttpGet("login/github")]
    public IActionResult LoginGitHub([FromQuery] string? returnUrl = null)
    {
        var props = new AuthenticationProperties
        {
            RedirectUri = Url.ActionLink(nameof(CompleteGitHub), values: new { returnUrl }) ?? "/auth/complete/github"
        };
        return Challenge(props, "GitHub");
    }

    [HttpGet("complete/google")]
    public async Task<IActionResult> CompleteGoogle([FromQuery] string? returnUrl, CancellationToken ct)
        => await CompleteExternal(provider: "google", returnUrl, ct);

    [HttpGet("complete/github")]
    public async Task<IActionResult> CompleteGitHub([FromQuery] string? returnUrl, CancellationToken ct)
        => await CompleteExternal(provider: "github", returnUrl, ct);

    [HttpGet("me")]
    [Authorize]
    public IActionResult Me()
    {
        var sub = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Ok(new { userId = sub });
    }

    [HttpPost("refresh")]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> Refresh(CancellationToken ct)
    {
        if (!Request.Cookies.TryGetValue(AuthCookies.RefreshTokenCookieName, out var refresh) ||
            string.IsNullOrWhiteSpace(refresh))
        {
            return Unauthorized(new { code = "not_authenticated", message = "Missing refresh token." });
        }

        try
        {
            var (accessToken, newRefresh) = await _sessionService.RotateRefreshToken(refresh, ct);
            SetSessionCookies(accessToken, newRefresh);
        }
        catch (InvalidOperationException)
        {
            return Unauthorized(new { code = "invalid_refresh_token", message = "Refresh token is invalid or expired." });
        }

        return Ok(new { status = "ok" });
    }

    [HttpPost("logout")]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        if (Request.Cookies.TryGetValue(AuthCookies.RefreshTokenCookieName, out var refresh) &&
            !string.IsNullOrWhiteSpace(refresh))
        {
            var tokenHash = RefreshTokenCrypto.HashToken(refresh, _sessionOptions.RefreshTokenPepper);
            var existing = await _identityStore.FindRefreshTokenByHash(tokenHash, ct);
            if (existing is not null)
            {
                await _identityStore.RevokeRefreshToken(existing.Id, DateTimeOffset.UtcNow, replacedByTokenId: null, ct);
            }
        }

        Response.Cookies.Delete(AuthCookies.AccessTokenCookieName);
        Response.Cookies.Delete(AuthCookies.RefreshTokenCookieName);
        Response.Cookies.Delete(AuthCookies.CsrfCookieName);

        return Ok(new { status = "ok" });
    }

    private async Task<IActionResult> CompleteExternal(string provider, string? returnUrl, CancellationToken ct)
    {
        var result = await HttpContext.AuthenticateAsync(ServiceCollectionExtensions.ExternalCookieScheme);
        if (!result.Succeeded || result.Principal is null)
        {
            return Unauthorized(new { code = "external_auth_failed", message = "External authentication failed." });
        }

        var subject = result.Principal.FindFirstValue(ClaimTypes.NameIdentifier);
        var email = result.Principal.FindFirstValue(ClaimTypes.Email);
        var displayName =
            result.Principal.FindFirstValue(ClaimTypes.Name) ??
            result.Principal.FindFirstValue("name") ??
            "";

        if (string.IsNullOrWhiteSpace(subject) || string.IsNullOrWhiteSpace(email))
        {
            await HttpContext.SignOutAsync(ServiceCollectionExtensions.ExternalCookieScheme);
            return BadRequest(new { code = "external_missing_claims", message = "Missing required identity claims." });
        }

        var (user, accessToken, refreshToken) = await _sessionService.CreateSessionFromExternalIdentity(
            new UpsertExternalIdentityCommand(
                Provider: provider,
                ProviderSubject: subject,
                Email: email,
                DisplayName: string.IsNullOrWhiteSpace(displayName) ? email : displayName
            ),
            ct);

        SetSessionCookies(accessToken, refreshToken);

        await HttpContext.SignOutAsync(ServiceCollectionExtensions.ExternalCookieScheme);

        var frontend = _config["Frontend:BaseUrl"] ?? "http://localhost:3000";
        var returnPath = NormalizeFrontendReturnPath(returnUrl);
        return Redirect(frontend.TrimEnd('/') + returnPath);
    }

    /// <summary>
    /// Allows only same-origin relative paths so the post-login redirect cannot be abused as an open redirect
    /// (e.g. <c>@evil.com</c> appended to the base URL).
    /// </summary>
    private static string NormalizeFrontendReturnPath(string? returnUrl)
    {
        if (string.IsNullOrWhiteSpace(returnUrl))
        {
            return "/";
        }

        // Relative URL only: must start with a single '/', not "//" (protocol-relative) or "\".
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

    private void SetSessionCookies(string accessToken, string refreshToken)
    {
        var now = DateTimeOffset.UtcNow;
        var secure = Request.IsHttps;

        Response.Cookies.Append(AuthCookies.AccessTokenCookieName, accessToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = secure,
            SameSite = SameSiteMode.Lax,
            Path = "/",
            Expires = now.Add(_sessionOptions.AccessTokenTtl)
        });

        Response.Cookies.Append(AuthCookies.RefreshTokenCookieName, refreshToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = secure,
            SameSite = SameSiteMode.Lax,
            Path = "/auth",
            Expires = now.Add(_sessionOptions.RefreshTokenTtl)
        });

        if (!Request.Cookies.ContainsKey(AuthCookies.CsrfCookieName))
        {
            var csrf = Guid.NewGuid().ToString("N");
            Response.Cookies.Append(AuthCookies.CsrfCookieName, csrf, new CookieOptions
            {
                HttpOnly = false,
                Secure = secure,
                SameSite = SameSiteMode.Lax,
                Path = "/",
                Expires = now.Add(_sessionOptions.RefreshTokenTtl)
            });
        }
    }
}

