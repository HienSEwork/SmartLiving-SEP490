namespace SmartLiving.BLL.DTOs.Auth;

public sealed record RegisterResponse(Guid UserId, string Email, string Status, bool OtpSent);

public sealed record AuthUserDto(Guid Id, string Email, string DisplayName, string? Phone, string Role, string Status);

public sealed record LoginResponse(
    string AccessToken,
    DateTime AccessTokenExpiresAt,
    string RefreshToken,
    DateTime RefreshTokenExpiresAt,
    AuthUserDto User);
