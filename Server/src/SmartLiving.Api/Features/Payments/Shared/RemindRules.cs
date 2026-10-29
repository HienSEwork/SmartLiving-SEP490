using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Payments;

/// <summary>Rules and message of the payment reminders the owner sends by hand.</summary>
public static class RemindRules
{
    public static bool CanRemind(MonthlyDueRow row, MonthlyDue due, DateTime now) =>
        row.ResidentUserId is not null
        && (due.LastRemindedAt is not { } last || now - last >= TimeSpan.FromHours(PaymentRules.RemindCooldownHours));

    /// <exception cref="BusinessException">RESIDENT_HAS_NO_ACCOUNT or ALREADY_REMINDED.</exception>
    public static void EnsureCanRemind(MonthlyDueRow row, MonthlyDue due, DateTime now)
    {
        if (row.ResidentUserId is null)
        {
            throw new BusinessException(ErrorKind.Conflict, "RESIDENT_HAS_NO_ACCOUNT",
                "This resident has no SmartLiving account to receive the reminder. Please contact them directly.");
        }
        if (!CanRemind(row, due, now))
        {
            throw new BusinessException(ErrorKind.Conflict, "ALREADY_REMINDED",
                $"The resident was already reminded within the last {PaymentRules.RemindCooldownHours} hours.");
        }
    }

    public static async Task NotifyAsync(PaymentAccessService access, MonthlyDueRow row, CancellationToken cancellationToken)
    {
        var owed = PaymentRules.Money(Math.Max(0, row.TotalAmount - row.PaidAmount));
        var when = access.Today > row.DueDate
            ? $"đã quá hạn {access.Today.DayNumber - row.DueDate.DayNumber} ngày (hạn {row.DueDate:dd/MM/yyyy})"
            : $"hạn thanh toán {row.DueDate:dd/MM/yyyy}";
        await access.NotifyResidentAsync(row, "Nhắc thanh toán tiền phòng",
            $"Chủ nhà nhắc bạn thanh toán kỳ {row.PeriodMonth}, phòng {row.RoomCode}: còn {owed}, {when}. "
            + await access.PaymentInstructionAsync(row, cancellationToken),
            cancellationToken);
    }
}
