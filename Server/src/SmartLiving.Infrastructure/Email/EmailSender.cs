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

    /// <summary>
    /// FE-01 UC-04 / UC-05: confirmation that the password was changed (<paramref name="how"/>: CHANGED or RESET), so the owner
    /// of the mailbox notices a change they did not make.
    /// </summary>
    Task SendPasswordChangedAsync(string email, string fullName, string how, DateTime changedAtUtc, CancellationToken cancellationToken);

    /// <summary>
    /// FE-05 UC-21: tells the mailbox that an owner created a resident account for it. Never carries the password; the
    /// owner hands the temporary one over, or the holder sets their own with Forgot Password.
    /// </summary>
    Task SendResidentAccountAsync(string email, string residentName, string ownerName, string signInLink,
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
        "PASSWORD_RESET" => ("Mã đặt lại mật khẩu SmartLiving",
            $"Mã đặt lại mật khẩu SmartLiving của bạn là {code}. Mã có hiệu lực trong 5 phút và chỉ dùng được một lần.\n\n" +
            "Nếu bạn không yêu cầu đặt lại mật khẩu, hãy bỏ qua email này; mật khẩu của bạn vẫn giữ nguyên."),
        _ => ("Xác thực email SmartLiving của bạn",
            $"Mã xác thực email SmartLiving của bạn là {code}. Mã có hiệu lực trong 5 phút và chỉ dùng được một lần.\n\n" +
            "Nếu bạn không đăng ký tài khoản SmartLiving, hãy bỏ qua email này."),
    };
}

internal static class InvitationEmailTemplate
{
    public static (string Subject, string Body) Build(string technicianName, string ownerName, string link, DateTime expiresAt) =>
        ("Lời mời tham gia SmartLiving với vai trò kỹ thuật viên",
            (string.IsNullOrWhiteSpace(technicianName) ? "Xin chào,\n\n" : $"Xin chào {technicianName},\n\n") +
            $"{ownerName} mời bạn tạo tài khoản kỹ thuật viên trên SmartLiving để nhận và cập nhật các việc sửa chữa.\n\n" +
            "Mở liên kết sau để nhập họ tên, số điện thoại, chuyên môn và tự đặt mật khẩu " +
            $"(dùng một lần, hết hạn lúc {expiresAt:dd/MM/yyyy HH:mm} UTC):\n{link}\n\n" +
            "Nếu bạn không biết lời mời này, hãy bỏ qua email.");
}

internal static class ResidentAccountEmailTemplate
{
    public static (string Subject, string Body) Build(string residentName, string ownerName, string email, string signInLink) =>
        ("Tài khoản cư dân SmartLiving của bạn đã được tạo",
            $"Xin chào {residentName},\n\n" +
            $"{ownerName} đã tạo cho bạn tài khoản cư dân trên SmartLiving để xem phòng, hợp đồng, khoản thu và báo sửa chữa.\n\n" +
            $"Đăng nhập tại {signInLink} bằng email {email} và mật khẩu tạm chủ trọ đưa cho bạn. " +
            "Lần đăng nhập đầu tiên bạn sẽ đặt mật khẩu mới. Bạn cũng có thể dùng Quên mật khẩu để tự đặt mật khẩu.\n\n" +
            "Nếu bạn không thuê trọ của người này, hãy dùng Quên mật khẩu để giữ quyền với tài khoản rồi gỡ liên kết trong ứng dụng.");
}

internal static class PasswordChangedEmailTemplate
{
    private static readonly TimeZoneInfo Vietnam = FindVietnamTimeZone();

    public static (string Subject, string Body) Build(string fullName, string how, DateTime changedAtUtc)
    {
        var local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(changedAtUtc, DateTimeKind.Utc), Vietnam);
        var action = how == "RESET" ? "được đặt lại qua mã OTP gửi tới email này" : "được đổi trong phần Đổi mật khẩu";
        return ("Mật khẩu SmartLiving của bạn vừa được thay đổi",
            $"Xin chào {fullName},\n\n" +
            $"Mật khẩu tài khoản SmartLiving của bạn đã {action} lúc {local:HH:mm dd/MM/yyyy} (giờ Việt Nam). " +
            "Mọi phiên đăng nhập cũ trên các thiết bị đã được đăng xuất.\n\n" +
            "Nếu không phải bạn thực hiện, hãy dùng chức năng Quên mật khẩu ngay để lấy lại tài khoản và liên hệ quản trị viên.");
    }

    private static TimeZoneInfo FindVietnamTimeZone()
    {
        foreach (var id in new[] { "Asia/Ho_Chi_Minh", "SE Asia Standard Time" })
        {
            if (TimeZoneInfo.TryFindSystemTimeZoneById(id, out var zone))
            {
                return zone;
            }
        }
        return TimeZoneInfo.CreateCustomTimeZone("UTC+7", TimeSpan.FromHours(7), "UTC+7", "UTC+7");
    }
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

    public Task SendPasswordChangedAsync(string email, string fullName, string how, DateTime changedAtUtc, CancellationToken cancellationToken)
    {
        LogPasswordChanged(logger, how, email);
        return Task.CompletedTask;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "[DEV EMAIL] Password {How} notice for {Email}")]
    private static partial void LogPasswordChanged(ILogger logger, string how, string email);

    public Task SendResidentAccountAsync(string email, string residentName, string ownerName, string signInLink,
        CancellationToken cancellationToken)
    {
        LogResidentAccount(logger, email);
        return Task.CompletedTask;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "[DEV EMAIL] Resident account notice for {Email}")]
    private static partial void LogResidentAccount(ILogger logger, string email);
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

    public Task SendPasswordChangedAsync(string email, string fullName, string how, DateTime changedAtUtc, CancellationToken cancellationToken)
    {
        var (subject, body) = PasswordChangedEmailTemplate.Build(fullName, how, changedAtUtc);
        return SendAsync(email, subject, body, cancellationToken);
    }

    public Task SendResidentAccountAsync(string email, string residentName, string ownerName, string signInLink,
        CancellationToken cancellationToken)
    {
        var (subject, body) = ResidentAccountEmailTemplate.Build(residentName, ownerName, email, signInLink);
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
