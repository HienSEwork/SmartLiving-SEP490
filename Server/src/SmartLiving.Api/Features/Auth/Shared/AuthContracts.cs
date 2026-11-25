namespace SmartLiving.Api.Features.Auth;

public sealed record AuthUserDto(Guid Id, string Email, string DisplayName, string? Phone, string Role, string Status);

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

/// <summary>Identity of the access token used for the current request (needed to revoke it on logout).</summary>
public sealed record CurrentSession(Guid UserId, string? TokenId, DateTime? TokenExpiresAt);
