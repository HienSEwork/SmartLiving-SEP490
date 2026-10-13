using SmartLiving.Domain.Entities;

namespace SmartLiving.Api.Features.Auth;

public sealed record RegisterRequest(string FullName, string Email, string? Phone, string Password, string ConfirmPassword, string? Role);

public sealed record LoginRequest(string Email, string Password);

public sealed record RefreshTokenRequest(string RefreshToken);

public sealed record LogoutRequest(string? RefreshToken);

public sealed record SendOtpRequest(string Email, string Purpose);

public sealed record VerifyEmailRequest(string Email, string Code);

public sealed record ForgotPasswordRequest(string Email);

public sealed record VerifyResetOtpRequest(string Email, string Code);

public sealed record ResetPasswordRequest(string Email, string Code, string NewPassword, string ConfirmPassword);

public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword, string ConfirmPassword);

/// <summary>Identity of the access token used for the current request (needed to revoke it on logout).</summary>
public sealed record CurrentSession(Guid UserId, string? TokenId, DateTime? TokenExpiresAt);
