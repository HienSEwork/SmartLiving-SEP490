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
}
