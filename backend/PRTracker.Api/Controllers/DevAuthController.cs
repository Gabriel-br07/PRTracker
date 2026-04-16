using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PRTracker.Api.Auth;
using PRTracker.Api.Bootstrap;
using PRTracker.Application.UseCases.Identity;
using SessionOptions = PRTracker.Application.UseCases.Identity.SessionOptions;
using PRTracker.Infrastructure.Persistence;

namespace PRTracker.Api.Controllers;

[ApiController]
[Route("auth")]
public sealed class DevAuthController : ControllerBase
{
    private readonly IWebHostEnvironment _env;
    private readonly DevSeedOptions _devSeed;
    private readonly SessionService _sessionService;
    private readonly SessionOptions _sessionOptions;
    private readonly AppDbContext _db;

    public DevAuthController(
        IWebHostEnvironment env,
        IOptions<DevSeedOptions> devSeed,
        SessionService sessionService,
        IOptions<SessionOptions> sessionOptions,
        AppDbContext db)
    {
        _env = env;
        _devSeed = devSeed.Value;
        _sessionService = sessionService;
        _sessionOptions = sessionOptions.Value;
        _db = db;
    }

    public sealed record DevLoginRequest(string Email, string Password);

    /// <summary>Development-only password login. Disabled outside Development or when DevSeed:Enabled is false.</summary>
    [HttpPost("dev/login")]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> DevLogin([FromBody] DevLoginRequest req, CancellationToken ct)
    {
        if (!_env.IsDevelopment() || !_devSeed.Enabled)
        {
            return NotFound();
        }

        var expectedEmail = (_devSeed.UserEmail ?? "").Trim();
        var expectedPassword = _devSeed.UserPassword ?? "";

        if (string.IsNullOrWhiteSpace(expectedEmail) || string.IsNullOrWhiteSpace(expectedPassword))
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new
            {
                code = "dev_login_not_configured",
                message = "Dev login is not configured (set DevSeed__UserPassword in local secrets)."
            });
        }

        var email = (req.Email ?? "").Trim();
        var password = req.Password ?? "";

        if (!SlowEqualsUtf8(email, expectedEmail) || !SlowEqualsUtf8(password, expectedPassword))
        {
            return Unauthorized(new { code = "invalid_credentials", message = "Invalid credentials." });
        }

        var user = await _db.Users.AsNoTracking()
            .FirstOrDefaultAsync(u => u.Email == expectedEmail, ct);

        if (user is null)
        {
            return Unauthorized(new { code = "invalid_credentials", message = "Invalid credentials." });
        }

        var record = new UserRecord(user.Id, user.Email, user.DisplayName);
        var (accessToken, refreshToken) = await _sessionService.CreateSessionForExistingUserAsync(record, ct);
        SetSessionCookies(accessToken, refreshToken);

        return Ok(new { status = "ok", userId = user.Id.ToString("D") });
    }

    private static bool SlowEqualsUtf8(string a, string b)
    {
        var ab = Encoding.UTF8.GetBytes(a);
        var bb = Encoding.UTF8.GetBytes(b);
        if (ab.Length != bb.Length)
        {
            return false;
        }

        return CryptographicOperations.FixedTimeEquals(ab, bb);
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
