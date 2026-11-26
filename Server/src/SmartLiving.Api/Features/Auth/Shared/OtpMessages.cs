namespace SmartLiving.Api.Features.Auth;

/// <summary>Messages of the OTP requests. BR-06: the same wording whether or not the email has an account.</summary>
internal static class OtpMessages
{
    public static string Sent(string email, int retryAfterSeconds) => retryAfterSeconds > 0
        ? $"Mã OTP vừa được gửi tới {email.Trim()} (nếu email đã đăng ký) và vẫn còn hiệu lực. Bạn có thể yêu cầu mã mới sau {retryAfterSeconds} giây."
        : $"Nếu email {email.Trim()} đã được đăng ký, mã OTP đã được gửi tới email đó.";
}
