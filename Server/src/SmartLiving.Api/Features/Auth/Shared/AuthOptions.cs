namespace SmartLiving.Api.Features.Auth;

/// <summary>Configuration section <c>Auth</c>.</summary>
public sealed class AuthOptions
{
    public const string Section = "Auth";

    public TimeSpan OtpLifetime { get; init; } = TimeSpan.FromMinutes(5);          // BR-02
    public TimeSpan OtpResendCooldown { get; init; } = TimeSpan.FromSeconds(60);
    public TimeSpan RefreshTokenLifetime { get; init; } = TimeSpan.FromDays(7);
    public int MaxFailedLoginAttempts { get; init; } = 5;                           // wrong passwords before a temporary lockout
    public TimeSpan LoginLockoutDuration { get; init; } = TimeSpan.FromMinutes(15);

    /// <summary>Browser clients keep the refresh token in this HttpOnly cookie (see <see cref="RefreshTokenCookieService"/>).</summary>
    public string RefreshCookieName { get; init; } = "sl_refresh";

    /// <summary>The cookie is sent only to the auth endpoints, never to the rest of the API.</summary>
    public string RefreshCookiePath { get; init; } = "/api/v1/auth";

    /// <summary>
    /// <c>Strict</c> when the portal and the gateway share a site (app.example.com / api.example.com, or localhost);
    /// <c>None</c> only if they are on different sites, which also needs HTTPS.
    /// </summary>
    public SameSiteMode RefreshCookieSameSite { get; init; } = SameSiteMode.Strict;

    /// <summary>HTTPS only. Browsers accept Secure cookies from http://localhost, so this stays true in development.</summary>
    public bool RefreshCookieSecure { get; init; } = true;
}
