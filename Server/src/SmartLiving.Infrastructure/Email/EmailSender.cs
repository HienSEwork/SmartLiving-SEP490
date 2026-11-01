using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Logging;

namespace SmartLiving.Infrastructure.Email;

public interface IEmailSender
{
    /// <param name="purpose">EMAIL_VERIFICATION or PASSWORD_RESET; selects the email wording.</param>
    Task SendOtpAsync(string email, string code, string purpose, CancellationToken cancellationToken);

    /// <summary>FE-14: invitation for a technician to create their own login; <paramref name="link"/> carries the one-time token.</summary>
    Task SendTechnicianInvitationAsync(string email, string technicianName, string ownerName, string link, DateTime expiresAt,
        CancellationToken cancellationToken);
}

public sealed class EmailOptions
{
    public const string Section = "Email";

    /// <summary><c>Log</c> (development: OTP written to the application log) or <c>Smtp</c>.</summary>
    public string Provider { get; init; } = "Log";
    public string FromAddress { get; init; } = "no-reply@smartliving.local";
    public string FromName { get; init; } = "SmartLiving";

    /// <summary>Address of the web portal, used to build links in emails (technician invitations).</summary>
    public string AppBaseUrl { get; init; } = "http://localhost:5173";
    public string SmtpHost { get; init; } = string.Empty;
    public int SmtpPort { get; init; } = 587;
    public bool SmtpEnableSsl { get; init; } = true;
    public string SmtpUsername { get; init; } = string.Empty;
    public string SmtpPassword { get; init; } = string.Empty;
}

internal static class OtpEmailTemplate
{
    public static (string Subject, string Body) Build(string code, string purpose) => purpose switch
    {
        "PASSWORD_RESET" => ("SmartLiving password reset code",
            $"Your SmartLiving password reset code is {code}. It expires in 5 minutes. If you did not request this, ignore this email."),
        _ => ("Xác thực email SmartLiving của bạn",
            $"Your SmartLiving verification code is {code}. It expires in 5 minutes."),
    };
}

internal static class InvitationEmailTemplate
{
    public static (string Subject, string Body) Build(string technicianName, string ownerName, string link, DateTime expiresAt) =>
        ("Lời mời tham gia SmartLiving với vai trò kỹ thuật viên",
            $"Xin chào {technicianName},\n\n" +
            $"{ownerName} mời bạn tạo tài khoản kỹ thuật viên trên SmartLiving để nhận và cập nhật các việc sửa chữa.\n\n" +
            $"Mở liên kết sau để tự đặt mật khẩu (dùng một lần, hết hạn lúc {expiresAt:dd/MM/yyyy HH:mm} UTC):\n{link}\n\n" +
            "Nếu bạn không biết lời mời này, hãy bỏ qua email.");
}

/// <summary>DEVELOPMENT ONLY: writes the OTP to the log instead of sending mail. Never enable in production.</summary>
public sealed partial class LogEmailSender(ILogger<LogEmailSender> logger) : IEmailSender
{
    public Task SendOtpAsync(string email, string code, string purpose, CancellationToken cancellationToken)
    {
        LogOtp(logger, purpose, email, code);
        return Task.CompletedTask;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "[DEV EMAIL] {Purpose} OTP for {Email}: {Code}")]
    private static partial void LogOtp(ILogger logger, string purpose, string email, string code);

    public Task SendTechnicianInvitationAsync(string email, string technicianName, string ownerName, string link, DateTime expiresAt,
        CancellationToken cancellationToken)
    {
        LogInvitation(logger, email, link);
        return Task.CompletedTask;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "[DEV EMAIL] Technician invitation for {Email}: {Link}")]
    private static partial void LogInvitation(ILogger logger, string email, string link);
}

public sealed class SmtpEmailSender(EmailOptions options) : IEmailSender
{
    public Task SendOtpAsync(string email, string code, string purpose, CancellationToken cancellationToken)
    {
        var (subject, body) = OtpEmailTemplate.Build(code, purpose);
        return SendAsync(email, subject, body, cancellationToken);
    }

    public Task SendTechnicianInvitationAsync(string email, string technicianName, string ownerName, string link, DateTime expiresAt,
        CancellationToken cancellationToken)
    {
        var (subject, body) = InvitationEmailTemplate.Build(technicianName, ownerName, link, expiresAt);
        return SendAsync(email, subject, body, cancellationToken);
    }

    private async Task SendAsync(string email, string subject, string body, CancellationToken cancellationToken)
    {
        using var message = new MailMessage(new MailAddress(options.FromAddress, options.FromName), new MailAddress(email))
        {
            Subject = subject,
            Body = body,
        };
        using var client = new SmtpClient(options.SmtpHost, options.SmtpPort)
        {
            EnableSsl = options.SmtpEnableSsl,
            Credentials = string.IsNullOrEmpty(options.SmtpUsername)
                ? null
                : new NetworkCredential(options.SmtpUsername, options.SmtpPassword),
        };
        await client.SendMailAsync(message, cancellationToken);
    }
}
