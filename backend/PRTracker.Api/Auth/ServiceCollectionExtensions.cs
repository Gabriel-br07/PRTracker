using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using PRTracker.Application.UseCases.Identity;
using SessionOptions = PRTracker.Application.UseCases.Identity.SessionOptions;

namespace PRTracker.Api.Auth;

public static class ServiceCollectionExtensions
{
    public const string ExternalCookieScheme = "External";

    public static IServiceCollection AddPrTrackerAuth(this IServiceCollection services, IConfiguration config)
    {
        services.AddOptions<SessionOptions>()
            .Bind(config.GetSection("Session"))
            .Validate(o => !string.IsNullOrWhiteSpace(o.JwtSigningKey), "Session:JwtSigningKey is required")
            .Validate(o => !string.IsNullOrWhiteSpace(o.RefreshTokenPepper), "Session:RefreshTokenPepper is required")
            .ValidateOnStart();

        services.AddScoped(sp => new AccessTokenIssuer(sp.GetRequiredService<IOptions<SessionOptions>>().Value));
        services.AddScoped(sp => new SessionService(
            sp.GetRequiredService<IOptions<SessionOptions>>().Value,
            sp.GetRequiredService<AccessTokenIssuer>(),
            sp.GetRequiredService<IIdentityStore>()));

        var authenticationBuilder = services
            .AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddCookie(ExternalCookieScheme, options =>
            {
                options.Cookie.Name = "prtracker_ext";
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
                options.ExpireTimeSpan = TimeSpan.FromMinutes(5);
                options.SlidingExpiration = false;
            })
            .AddJwtBearer(JwtBearerDefaults.AuthenticationScheme, options =>
            {
                var session = config.GetSection("Session").Get<SessionOptions>() ?? new SessionOptions
                {
                    JwtSigningKey = "",
                    RefreshTokenPepper = ""
                };
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = session.Issuer,
                    ValidateAudience = true,
                    ValidAudience = session.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(session.JwtSigningKey)),
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromSeconds(30)
                };

                options.Events = new JwtBearerEvents
                {
                    OnMessageReceived = ctx =>
                    {
                        // Read access token from HttpOnly cookie for SSR-friendly auth.
                        if (ctx.Request.Cookies.TryGetValue(AuthCookies.AccessTokenCookieName, out var token) &&
                            !string.IsNullOrWhiteSpace(token))
                        {
                            ctx.Token = token;
                        }

                        return Task.CompletedTask;
                    },
                    OnTokenValidated = ctx =>
                    {
                        var fpClaim = ctx.Principal?.FindFirst(SessionFingerprint.JwtClaimType)?.Value;
                        if (!ctx.Request.Cookies.TryGetValue(AuthCookies.FingerprintCookieName, out var fpCookie) ||
                            string.IsNullOrWhiteSpace(fpCookie) ||
                            !SessionFingerprint.MatchesCookieToClaim(fpCookie, fpClaim))
                        {
                            ctx.Fail(new SecurityTokenValidationException("Invalid session fingerprint."));
                        }

                        return Task.CompletedTask;
                    }
                };
            });

        // OAuth handlers reject empty ClientId at runtime; only register when fully configured.
        if (!string.IsNullOrWhiteSpace(config["Auth:Google:ClientId"]) &&
            !string.IsNullOrWhiteSpace(config["Auth:Google:ClientSecret"]))
        {
            authenticationBuilder.AddGoogle("Google", options =>
            {
                options.SignInScheme = ExternalCookieScheme;
                options.ClientId = config["Auth:Google:ClientId"]!;
                options.ClientSecret = config["Auth:Google:ClientSecret"]!;
                options.CallbackPath = "/auth/callback/google";
            });
        }

        if (!string.IsNullOrWhiteSpace(config["Auth:GitHub:ClientId"]) &&
            !string.IsNullOrWhiteSpace(config["Auth:GitHub:ClientSecret"]))
        {
            authenticationBuilder.AddGitHub("GitHub", options =>
            {
                options.SignInScheme = ExternalCookieScheme;
                options.ClientId = config["Auth:GitHub:ClientId"]!;
                options.ClientSecret = config["Auth:GitHub:ClientSecret"]!;
                options.CallbackPath = "/auth/callback/github";
                options.Scope.Add("read:user");
                options.Scope.Add("user:email");
            });
        }

        services.AddAuthorization();

        return services;
    }
}

