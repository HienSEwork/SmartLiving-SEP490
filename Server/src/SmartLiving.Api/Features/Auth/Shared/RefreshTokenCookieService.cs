namespace SmartLiving.Api.Features.Auth;

/// <summary>
/// HTTP side of a session for browser clients. A request carrying <c>X-Auth-Mode: cookie</c> (admin-web) gets its refresh
/// token in an HttpOnly, Secure, SameSite cookie scoped to <c>/api/v1/auth</c>, never in the JSON body, so script running
/// in the page (XSS) cannot read or steal it. Other clients (mobile) keep receiving and sending it in the body.
/// The custom header also protects the cookie endpoints from CSRF: a cross-site form cannot set it, and a cross-site
/// script needs a CORS preflight that the gateway refuses for unknown origins.
/// </summary>
public sealed class RefreshTokenCookieService(AuthOptions options)
{
    public const string ModeHeader = "X-Auth-Mode";
    public const string CookieMode = "cookie";

    public static bool IsCookieMode(HttpRequest request) =>
        string.Equals(request.Headers[ModeHeader].ToString(), CookieMode, StringComparison.OrdinalIgnoreCase);

    /// <summary>The refresh token presented by the caller: the cookie for browser clients, the body for the others.</summary>
    public string? Read(HttpRequest request, string? fromBody) =>
        IsCookieMode(request) ? request.Cookies[options.RefreshCookieName] : fromBody;

    /// <summary>For browser clients, moves the refresh token from the response body into the cookie.</summary>
    public LoginResponse Deliver(HttpContext http, LoginResponse session)
    {
        if (!IsCookieMode(http.Request) || session.RefreshToken is null)
        {
            return session;
        }
        http.Response.Cookies.Append(options.RefreshCookieName, session.RefreshToken, CookieOptions(session.RefreshTokenExpiresAt));
        return session with { RefreshToken = null };
    }

    /// <summary>Removes the cookie (logout, refused refresh).</summary>
    public void Clear(HttpContext http)
    {
        if (IsCookieMode(http.Request) || http.Request.Cookies.ContainsKey(options.RefreshCookieName))
        {
            http.Response.Cookies.Delete(options.RefreshCookieName, CookieOptions(null));
        }
    }

    private CookieOptions CookieOptions(DateTime? expiresAt) => new()
    {
        HttpOnly = true,
        Secure = options.RefreshCookieSecure,
        SameSite = options.RefreshCookieSameSite,
        Path = options.RefreshCookiePath,
        IsEssential = true,
        Expires = expiresAt is { } at ? new DateTimeOffset(DateTime.SpecifyKind(at, DateTimeKind.Utc)) : null,
    };
}
