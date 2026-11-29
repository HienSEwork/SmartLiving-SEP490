using System.Globalization;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Payments;

public sealed class GenerateDuesHandler(
    IMonthlyDueRepository dueRepository, IMaintenanceChargeRepository charges, PaymentAccessService access)
{
    /// <summary>
    /// How far back a period can be billed. A period is billed once it has started (usually the month just ended, at
    /// the start of the next month): a future month has no utility bill yet and would charge rent only.
    /// </summary>
    public const int MaxMonthsBack = 12;

    /// <summary>
    /// UC-23.1 / UC-107: one due per active contract of the period (BR-48) combining the contract's monthly rent and the
    /// utility bill issued for the room and period by FE-09 (0 while none is issued, reported as a warning). The due date
    /// is the contract's payment day of the following month, clamped to the month's last day.
    /// Running it again never bills twice: a contract with a due is skipped, except that a due created before its
    /// utility bill was issued, still unpaid or partly paid, gets the bill added so rent and utilities are paid together.
    /// A new due also carries, as other charges, the repair costs the resident bears that are not billed yet (FE-13);
    /// a due that already exists never gets them added, so the resident is never charged after being told the amount.
    /// </summary>
    /// <exception cref="BusinessException">
    /// MSG02 / MSG03 for a missing, malformed or out-of-range period; NOT_FOUND for another owner's Mini-House;
    /// NO_CONTRACTS_IN_PERIOD when no active contract covers the period; DUES_ALREADY_GENERATED when every contract
    /// already has its due and no new bill can be added; NOTHING_TO_BILL when the remaining contracts have nothing to charge.
    /// </exception>
    public async Task<GenerateDuesResponse> HandleAsync(Actor actor, GenerateDuesRequest request, CancellationToken cancellationToken)
    {
        var scope = PaymentAccessService.ScopeOf(actor);
        var current = new DateOnly(access.Today.Year, access.Today.Month, 1);
        var start = ParsePeriod(request.Period, current);
        var period = start.ToString("yyyy-MM", CultureInfo.InvariantCulture);
        var label = Label(start);
        if (request.MiniHouseId is { } houseId
            && !await dueRepository.IsActiveMiniHouseOfOwnerAsync(actor.UserId, houseId, cancellationToken))
        {
            throw BusinessException.NotFound("mini-house");     // BR-05: never reveal another owner's house
        }

        var end = start.AddMonths(1).AddDays(-1);
        var candidates = await dueRepository.ListCandidatesAsync(actor.UserId, request.MiniHouseId, period, start, end, cancellationToken);
        if (candidates.Count == 0)
        {
            throw new BusinessException(ErrorKind.Conflict, "NO_CONTRACTS_IN_PERIOD",
                $"Không có hợp đồng nào đang hiệu lực trong kỳ {label}, nên không có khoản thu nào để tạo. "
                + "Hãy kiểm tra hợp đồng thuê (đã kích hoạt, thời hạn bao gồm kỳ này).", "period");
        }

        var skipped = new List<SkippedDueResponse>();
        var warnings = new List<string>();
        var created = new HashSet<Guid>();
        var updated = new HashSet<Guid>();
        foreach (var plan in DuePlanner.Plan(candidates, start, access.Today))
        {
            var c = plan.Candidate;
            if (plan.Action == DueAction.Skip)
            {
                skipped.Add(Skip(c, plan.Note ?? "Đã có khoản phải thu cho kỳ này."));
                continue;
            }
            if (plan.Action == DueAction.AddUtilities)
            {
                // Checked again on the tracked due: it may have been paid meanwhile.
                var due = await dueRepository.GetByIdAsync(c.DueId!.Value, cancellationToken);
                if (due is null || !due.CanAddUtilities)
                {
                    skipped.Add(Skip(c, "Đã có khoản phải thu cho kỳ này (đã thanh toán hoặc quá hạn), không cộng thêm hóa đơn điện nước."));
                    continue;
                }
                due.AddUtilities(plan.BillId!.Value, plan.Utility, access.Today, access.Now);
                updated.Add(due.Id);
                continue;
            }

            if (plan.BillId is null)
            {
                warnings.Add($"Phòng {c.RoomCode} ({c.MiniHouseName}): chưa phát hành hóa đơn điện nước kỳ {label}, khoản thu chỉ gồm tiền thuê. "
                             + "Tạo hóa đơn ở trang Hóa đơn điện nước rồi bấm tạo khoản thu lại để cộng vào khoản này.");
            }
            if (plan.RentDays < plan.DaysInPeriod)
            {
                warnings.Add($"Phòng {c.RoomCode} ({c.MiniHouseName}): tiền phòng tính theo {plan.RentDays}/{plan.DaysInPeriod} ngày ở trong kỳ.");
            }
            if (plan.DueDate < access.Today)
            {
                warnings.Add($"Phòng {c.RoomCode} ({c.MiniHouseName}): hạn thanh toán {plan.DueDate:dd/MM/yyyy} đã qua, khoản thu được ghi nhận là quá hạn.");
            }
            var dueId = Guid.NewGuid();
            var repairs = await charges.BillPendingAsync(c.ContractId, dueId, access.Now, cancellationToken);
            var newDue = new MonthlyDue(dueId, c.ContractId, plan.BillId, period, plan.Rent ?? 0, plan.Utility, repairs, plan.DueDate, access.Now);
            await dueRepository.AddAsync(newDue, cancellationToken);
            created.Add(newDue.Id);
        }


        if (created.Count == 0 && updated.Count == 0)
        {
            if (candidates.All(c => c.HasDue))
            {
                throw new BusinessException(ErrorKind.Conflict, "DUES_ALREADY_GENERATED",
                    $"Tất cả {candidates.Count} hợp đồng đã có khoản thu kỳ {label} và không có hóa đơn điện nước mới để cộng thêm. Không tạo trùng khoản thu.",
                    "period");
            }
            throw new BusinessException(ErrorKind.Conflict, "NOTHING_TO_BILL",
                $"Không tạo được khoản thu nào cho kỳ {label}: các hợp đồng còn lại không có tiền thuê hoặc hóa đơn điện nước để thu.", "period");
        }
        foreach (var id in created)
        {
            await access.AuditAsync(actor, PaymentAuditAction.GenerateDues, nameof(MonthlyDue), id, $"Period {period}.", cancellationToken);
        }
        foreach (var id in updated)
        {
            await access.AuditAsync(actor, PaymentAuditAction.AddDueUtilities, nameof(MonthlyDue), id, $"Period {period}: utility bill added.", cancellationToken);
        }
        await access.SaveAsync(cancellationToken);
        // A past period becomes overdue right away; the monitor updates the status (and tells resident and owner once).
        await access.RefreshAsync(scope, cancellationToken);

        var rows = (await dueRepository.ListRowsAsync(scope, new MonthlyDueFilter(period, null, request.MiniHouseId), cancellationToken))
            .Where(r => created.Contains(r.Id) || updated.Contains(r.Id))
            .ToList();
        foreach (var row in rows)
        {
            var title = created.Contains(row.Id) ? $"Khoản phải thu kỳ {label}" : $"Khoản thu kỳ {label} đã cộng tiền điện nước";
            await access.NotifyResidentAsync(row, title,
                $"Phòng {row.RoomCode} ({row.MiniHouseName}): {Breakdown(row)}, hạn thanh toán {row.DueDate:dd/MM/yyyy}. "
                + await access.PaymentInstructionAsync(row, cancellationToken),
                cancellationToken);
        }
        return new GenerateDuesResponse(period, created.Count,
            rows.Where(r => created.Contains(r.Id)).Select(r => PaymentMapping.ToResponse(r, access.Today)).ToList(),
            rows.Where(r => updated.Contains(r.Id)).Select(r => PaymentMapping.ToResponse(r, access.Today)).ToList(),
            skipped, warnings);
    }

    /// <summary>"tổng 4.195.000 đ (tiền thuê 3.500.000 đ + điện nước 595.000 đ + sửa chữa 100.000 đ)".</summary>
    private static string Breakdown(MonthlyDueRow row)
    {
        if (row.UtilityAmount <= 0 && row.OtherAmount <= 0)
        {
            return PaymentRules.Money(row.TotalAmount);
        }
        var parts = $"tiền thuê {PaymentRules.Money(row.RentAmount)}";
        if (row.UtilityAmount > 0)
        {
            parts += $" + điện nước {PaymentRules.Money(row.UtilityAmount)}";
        }
        if (row.OtherAmount > 0)
        {
            parts += $" + sửa chữa {PaymentRules.Money(row.OtherAmount)}";
        }
        return $"tổng {PaymentRules.Money(row.TotalAmount)} ({parts})";
    }

    private static SkippedDueResponse Skip(DueCandidateRow c, string reason) => new(c.ContractNo, c.RoomCode, c.MiniHouseName, reason);

    /// <summary>Required <c>yyyy-MM</c> period from <see cref="MaxMonthsBack"/> months back to the current month.</summary>
    public static DateOnly ParsePeriod(string? value, DateOnly current)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new BusinessException(ErrorKind.Validation, "MSG02", "Vui lòng chọn kỳ thu.", "period");
        }
        if (!DateOnly.TryParseExact(value.Trim() + "-01", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var start))
        {
            throw PaymentRules.Invalid("period", "Kỳ thu không hợp lệ (định dạng tháng/năm).");
        }
        if (start > current)
        {
            throw PaymentRules.Invalid("period",
                $"Chưa thể tạo khoản thu kỳ {Label(start)}: tháng này chưa đến nên chưa có hóa đơn điện nước. Khoản thu được lập khi tháng đã diễn ra (thường là đầu tháng sau).");
        }
        var first = current.AddMonths(-MaxMonthsBack);
        if (start < first)
        {
            throw PaymentRules.Invalid("period", $"Chỉ tạo được khoản thu từ kỳ {Label(first)} đến kỳ {Label(current)}.");
        }
        return start;
    }

    public static string Label(DateOnly month) => month.ToString("MM/yyyy", CultureInfo.InvariantCulture);
}
