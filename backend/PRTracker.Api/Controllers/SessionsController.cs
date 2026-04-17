using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using PRTracker.Api.Auth;
using PRTracker.Application.UseCases.Identity;
using SessionOptions = PRTracker.Application.UseCases.Identity.SessionOptions;

namespace PRTracker.Api.Controllers;

[ApiController]
[Route("sessions")]
public sealed class SessionsController : ControllerBase
{
    private const int MaxEmailLength = 320;
    private const int MaxPasswordLength = 500;

    private readonly SessionService _sessionService;
    private readonly SessionOptions _sessionOptions;
    private readonly IIdentityStore _identityStore;
    private readonly ICredentialAuthentication _credentialAuthentication;

    public SessionsController(
        SessionService sessionService,
        IOptions<SessionOptions> sessionOptions,
        IIdentityStore identityStore,
        ICredentialAuthentication credentialAuthentication)
    {
        _sessionService = sessionService;
        _sessionOptions = sessionOptions.Value;
        _identityStore = identityStore;
        _credentialAuthentication = credentialAuthentication;
    }

    public sealed record CreateSessionRequest(string Email, string Password);

    /// <summary>Email/password login; sets HttpOnly JWT and refresh cookies.</summary>
    [HttpPost]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> CreateSession([FromBody] CreateSessionRequest req, CancellationToken ct)
    {
        var email = (req.Email ?? "").Trim();
        var password = req.Password ?? "";

        if (email.Length == 0 || email.Length > MaxEmailLength ||
            password.Length == 0 || password.Length > MaxPasswordLength)
        {
            return Unauthorized(new { code = "invalid_credentials", message = "Invalid credentials." });
        }

        var user = await _credentialAuthentication.AuthenticateWithPasswordAsync(email, password, ct);
        if (user is null)
        {
            return Unauthorized(new { code = "invalid_credentials", message = "Invalid credentials." });
        }

        var (accessToken, refreshToken, fingerprintPlainHex) =
            await _sessionService.CreateSessionForExistingUserAsync(user, ct);
        Response.AppendSessionCookies(Request, _sessionOptions, accessToken, refreshToken, fingerprintPlainHex);

        return Ok(new { status = "ok", userId = user.UserId.ToString("D") });
    }

    [HttpGet("current")]
    [Authorize]
    public IActionResult GetCurrent()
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
            var (accessToken, newRefresh, fingerprintPlainHex) = await _sessionService.RotateRefreshToken(refresh, ct);
            Response.AppendSessionCookies(Request, _sessionOptions, accessToken, newRefresh, fingerprintPlainHex);
        }
        catch (InvalidOperationException)
        {
            return Unauthorized(new { code = "invalid_refresh_token", message = "Refresh token is invalid or expired." });
        }

        return Ok(new { status = "ok" });
    }

    [HttpDelete("current")]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> DeleteCurrent(CancellationToken ct)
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

        Response.Cookies.Delete(AuthCookies.AccessTokenCookieName, new CookieOptions { Path = "/" });
        Response.Cookies.Delete(AuthCookies.FingerprintCookieName, new CookieOptions { Path = "/" });
        Response.Cookies.Delete(AuthCookies.RefreshTokenCookieName, new CookieOptions { Path = "/auth" });
        Response.Cookies.Delete(AuthCookies.CsrfCookieName, new CookieOptions { Path = "/" });

        return Ok(new { status = "ok" });
    }
}
