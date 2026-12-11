namespace SmartLiving.Api.Features.Technicians;

/// <summary>What the owner is told after sending an invitation.</summary>
internal static class InvitationMessages
{
    public static string Sent(InviteTechnicianResponse result) =>
        result.ExistingAccount
            ? "Đã gửi lời mời đến tài khoản kỹ thuật viên. Kỹ thuật viên cần chấp nhận lời mời sau khi đăng nhập."
            : result.EmailSent
                ? "Đã gửi lời mời tạo tài khoản."
                : "Đã tạo lời mời nhưng chưa gửi được email. Hãy gửi lại.";
}
