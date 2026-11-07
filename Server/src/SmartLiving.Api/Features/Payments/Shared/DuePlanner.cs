using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Payments;

/// <summary>What generating the dues of a period does for one contract.</summary>
public static class DueAction
{
    /// <summary>A new due: rent of the period plus the room's issued utility bill, if any.</summary>
    public const string Create = "Create";
    /// <summary>The contract's due already exists without utilities: the bill issued since is added to it.</summary>
    public const string AddUtilities = "AddUtilities";
    /// <summary>Nothing to do (the reason says why).</summary>
    public const string Skip = "Skip";
}

/// <summary>
/// The plan for one contract. <see cref="RentDays"/> of <see cref="DaysInPeriod"/> is the part of the month the contract
/// covers: a contract starting or ending within the month pays the rent of those days only.
/// </summary>
public sealed record DuePlan(DueCandidateRow Candidate, string Action, decimal? Rent, int RentDays, int DaysInPeriod,
    Guid? BillId, decimal Utility, DateOnly DueDate, string? Note)
{
    public decimal Total => (Rent ?? 0) + Utility;
}

/// <summary>
/// UC-23.1 / UC-107 rules shared by the preview and the generation of the dues of a period: one due per contract and
/// period (BR-48) = rent + the utility bill issued by FE-09 for the room and period. The due date is the contract's
/// payment day of the following month, clamped to the month's last day.
/// </summary>
public static class DuePlanner
{
    /// <summary>Rent of a partial month is rounded to the nearest 1,000 VND.</summary>
    private const decimal RentRounding = 1_000m;

    public static IReadOnlyList<DuePlan> Plan(IReadOnlyList<DueCandidateRow> candidates, DateOnly periodStart, DateOnly today)
    {
        var end = periodStart.AddMonths(1).AddDays(-1);
        var next = periodStart.AddMonths(1);
        var days = end.Day;
        var charged = new HashSet<Guid>();      // a bill is charged by one due only
        var plans = new List<DuePlan>();
        foreach (var c in candidates)
        {
            var bill = c.InvoiceId is { } invoiceId && charged.Add(invoiceId) ? c.InvoiceId : null;
            var utility = bill is null ? 0 : c.InvoiceTotal ?? 0;
            var day = Math.Clamp(c.PaymentDueDay, 1, DateTime.DaysInMonth(next.Year, next.Month));
            var dueDate = new DateOnly(next.Year, next.Month, day);

            if (c.DueId is not null)
            {
                var open = c.DueStatus is MonthlyDueStatus.Unpaid or MonthlyDueStatus.PartiallyPaid;
                if (bill is not null && open && !c.DueHasBill)
                {
                    plans.Add(new DuePlan(c, DueAction.AddUtilities, null, 0, days, bill, utility, dueDate,
                        $"Đã có khoản thu kỳ này: cộng thêm hóa đơn điện nước {c.InvoiceNo}."));
                    continue;
                }
                if (bill is not null)
                {
                    charged.Remove(bill.Value);
                }
                plans.Add(new DuePlan(c, DueAction.Skip, null, 0, days, null, 0, dueDate, bill is null
                    ? "Đã có khoản thu kỳ này."
                    : "Đã có khoản thu kỳ này (đã thanh toán hoặc quá hạn), không cộng thêm hóa đơn điện nước."));
                continue;
            }

            var (rent, rentDays) = Rent(c, periodStart, end);
            if (rent + utility <= 0)
            {
                plans.Add(new DuePlan(c, DueAction.Skip, rent, rentDays, days, null, 0, dueDate, "Không có tiền thuê hoặc hóa đơn điện nước để thu."));
                continue;
            }
            var notes = new List<string>();
            if (rentDays < days)
            {
                notes.Add($"Tiền phòng tính {rentDays}/{days} ngày (hợp đồng {Range(c, periodStart, end)}).");
            }
            if (bill is null)
            {
                notes.Add("Chưa có hóa đơn điện nước: khoản thu chỉ gồm tiền phòng, bấm tạo lại sau khi tạo hóa đơn để cộng vào.");
            }
            if (dueDate < today)
            {
                notes.Add($"Hạn {dueDate:dd/MM/yyyy} đã qua: khoản thu sẽ ghi nhận quá hạn ngay.");
            }
            plans.Add(new DuePlan(c, DueAction.Create, rent, rentDays, days, bill, utility, dueDate, notes.Count == 0 ? null : string.Join(" ", notes)));
        }
        return plans;
    }

    /// <summary>
    /// Rent for the days of the month the contract covers: the full monthly rent for a whole month, otherwise
    /// rent × days / days in month, rounded to the nearest 1,000 VND.
    /// </summary>
    public static (decimal Rent, int Days) Rent(DueCandidateRow c, DateOnly periodStart, DateOnly periodEnd)
    {
        var from = c.ContractStart > periodStart ? c.ContractStart : periodStart;
        var to = c.ContractEnd < periodEnd ? c.ContractEnd : periodEnd;
        var days = Math.Max(0, to.DayNumber - from.DayNumber + 1);
        if (days >= periodEnd.Day)
        {
            return (c.MonthlyRent, periodEnd.Day);
        }
        var rent = decimal.Round(c.MonthlyRent * days / periodEnd.Day / RentRounding, 0, MidpointRounding.AwayFromZero) * RentRounding;
        return (rent, days);
    }

    private static string Range(DueCandidateRow c, DateOnly periodStart, DateOnly periodEnd)
    {
        var from = c.ContractStart > periodStart ? c.ContractStart : periodStart;
        var to = c.ContractEnd < periodEnd ? c.ContractEnd : periodEnd;
        return $"{from:dd/MM} – {to:dd/MM}";
    }
}
