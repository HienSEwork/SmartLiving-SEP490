namespace SmartLiving.Api.Features.Auth;

/// <summary><see cref="MustChangePassword"/>: still on a temporary password, so only the password can be changed.</summary>
public sealed record AuthUserDto(Guid Id, string Email, string DisplayName, string? Phone, string Role, string Status,
    bool MustChangePassword = false);

/// <summary>
/// Access token (short-lived) and rotating refresh token of a new session. <see cref="RefreshToken"/> is null for browser
/// clients, which receive it in an HttpOnly cookie instead (<see cref="RefreshTokenCookieService"/>).
/// </summary>
public sealed record LoginResponse(
    string AccessToken,
    DateTime AccessTokenExpiresAt,
    string? RefreshToken,
    DateTime RefreshTokenExpiresAt,
    AuthUserDto User);

/// <summary>
/// Answer to an OTP request: <see cref="RetryAfterSeconds"/> is 0 when a new code was emailed, otherwise the seconds left
/// in the resend cooldown (the code sent before stays valid). The client starts its resend countdown from this value.
/// </summary>
public sealed record OtpSendResponse(int RetryAfterSeconds);

/// <summary>Identity of the access token used for the current request (needed to revoke it on logout).</summary>
public sealed record CurrentSession(Guid UserId, string? TokenId, DateTime? TokenExpiresAt);
