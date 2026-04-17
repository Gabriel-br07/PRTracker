namespace PRTracker.Api.Auth;

public static class AuthCookies
{
    public const string AccessTokenCookieName = "prtracker_at";
    public const string RefreshTokenCookieName = "prtracker_rt";
    public const string FingerprintCookieName = "prtracker_fp";
    public const string CsrfCookieName = "prtracker_csrf";
    public const string CsrfHeaderName = "X-CSRF";
}

