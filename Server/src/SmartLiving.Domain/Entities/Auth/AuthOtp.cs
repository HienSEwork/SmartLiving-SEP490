namespace SmartLiving.Domain.Entities;

public static class OtpPurpose
{
    public const string EmailVerification = "EMAIL_VERIFICATION";
    public const string PasswordReset = "PASSWORD_RESET";

    public static bool IsValid(string? purpose) => purpose is EmailVerification or PasswordReset;
}

/// <summary>One-time password sent by email (BR-02, BR-06). Only a hash of the code is stored.</summary>
public sealed class AuthOtp
{
    public const int MaxFailedAttempts = 5;

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public string Purpose { get; private set; } = OtpPurpose.EmailVerification;
    public string CodeHash { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public DateTime? ConsumedAt { get; private set; }
    public int FailedAttempts { get; private set; }

    private AuthOtp() { }

    public AuthOtp(Guid id, Guid userId, string purpose, string codeHash, DateTime now, TimeSpan lifetime)
    {
        Id = id;
        UserId = userId;
        Purpose = purpose;
        CodeHash = codeHash;
        CreatedAt = now;
        ExpiresAt = now.Add(lifetime);
    }

    public bool IsUsable(DateTime now) => ConsumedAt is null && now < ExpiresAt && FailedAttempts < MaxFailedAttempts;

    public void RegisterFailedAttempt() => FailedAttempts++;

    /// <summary>Single use: once consumed (or superseded) the code can never be accepted again.</summary>
    public void Consume(DateTime now) => ConsumedAt ??= now;
}
