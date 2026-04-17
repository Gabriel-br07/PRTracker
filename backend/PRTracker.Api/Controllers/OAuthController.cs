using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using PRTracker.Api.Auth;
using PRTracker.Application.UseCases.Identity;
using SessionOptions = PRTracker.Application.UseCases.Identity.SessionOptions;

namespace PRTracker.Api.Controllers;

[ApiController]
[Route("oauth")]
public sealed class OAuthController : ControllerBase
{
    /// <summary>
    /// Stored in OAuth correlation state (not on the provider callback URL query string).
    /// </summary>
    private const string FrontendReturnPathPropertyKey = "prtracker.frontend_return_path";

    private readonly SessionService _sessionService;
    private readonly SessionOptions _sessionOptions;
    private readonly IConfiguration _config;

    public OAuthController(
        SessionService sessionService,
        IOptions<SessionOptions> sessionOptions,
        IConfiguration config)
    {
        _sessionService = sessionService;
        _sessionOptions = sessionOptions.Value;
        _config = config;
    }

    [HttpGet("google")]
    public IActionResult LoginGoogle([FromQuery] string? returnUrl = null)
    {
        if (string.IsNullOrWhiteSpace(_config["Auth:Google:ClientId"]) ||
            string.IsNullOrWhiteSpace(_config["Auth:Google:ClientSecret"]))
        {
            return StatusCode(
                StatusCodes.Status503ServiceUnavailable,
                new { code = "oauth_not_configured", message = "Google OAuth is not configured." });
        }

        var props = new AuthenticationProperties
        {
            // Must not rely on query parameters here: the provider only calls the registered callback path.
            RedirectUri = Url.ActionLink(nameof(CompleteGoogle)) ?? "/oauth/google/complete"
        };
        props.Items[FrontendReturnPathPropertyKey] =
            SessionCookieExtensions.NormalizeFrontendReturnPath(returnUrl);
        return Challenge(props, "Google");
    }

    [HttpGet("github")]
    public IActionResult LoginGitHub([FromQuery] string? returnUrl = null)
    {
        if (string.IsNullOrWhiteSpace(_config["Auth:GitHub:ClientId"]) ||
            string.IsNullOrWhiteSpace(_config["Auth:GitHub:ClientSecret"]))
        {
            return StatusCode(
                StatusCodes.Status503ServiceUnavailable,
                new { code = "oauth_not_configured", message = "GitHub OAuth is not configured." });
        }

        var props = new AuthenticationProperties
        {
            RedirectUri = Url.ActionLink(nameof(CompleteGitHub)) ?? "/oauth/github/complete"
        };
        props.Items[FrontendReturnPathPropertyKey] =
            SessionCookieExtensions.NormalizeFrontendReturnPath(returnUrl);
        return Challenge(props, "GitHub");
    }

    [HttpGet("google/complete")]
    public async Task<IActionResult> CompleteGoogle(CancellationToken ct)
        => await CompleteExternal(provider: "google", ct);

    [HttpGet("github/complete")]
    public async Task<IActionResult> CompleteGitHub(CancellationToken ct)
        => await CompleteExternal(provider: "github", ct);

    private async Task<IActionResult> CompleteExternal(string provider, CancellationToken ct)
    {
        var result = await HttpContext.AuthenticateAsync(ServiceCollectionExtensions.ExternalCookieScheme);
        if (!result.Succeeded || result.Principal is null)
        {
            return Unauthorized(new { code = "external_auth_failed", message = "External authentication failed." });
        }

        var returnUrl = result.Properties?.Items.TryGetValue(FrontendReturnPathPropertyKey, out var stored)
                == true
            ? stored
            : null;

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

        var (_, accessToken, refreshToken, fingerprintPlainHex) = await _sessionService.CreateSessionFromExternalIdentity(
            new UpsertExternalIdentityCommand(
                Provider: provider,
                ProviderSubject: subject,
                Email: email,
                DisplayName: string.IsNullOrWhiteSpace(displayName) ? email : displayName
            ),
            ct);

        Response.AppendSessionCookies(Request, _sessionOptions, accessToken, refreshToken, fingerprintPlainHex);

        await HttpContext.SignOutAsync(ServiceCollectionExtensions.ExternalCookieScheme);

        var frontend = _config["Frontend:BaseUrl"] ?? "http://localhost:3000";
        var returnPath = SessionCookieExtensions.NormalizeFrontendReturnPath(returnUrl);
        return Redirect(frontend.TrimEnd('/') + returnPath);
    }
}
