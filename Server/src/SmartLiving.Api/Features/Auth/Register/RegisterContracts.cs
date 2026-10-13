namespace SmartLiving.Api.Features.Auth;

public sealed record RegisterRequest(string FullName, string Email, string? Phone, string Password, string ConfirmPassword, string? Role);

public sealed record RegisterResponse(Guid UserId, string Email, string Status, bool OtpSent);
