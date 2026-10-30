using System.Globalization;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Payments;

public sealed class GenerateDuesHandler(IMonthlyDueRepository dueRepository, PaymentAccessService access)
{
    /// <summary>How far back and ahead of the current month a period can be billed.</summary>
    public const int MaxMonthsBack = 12;
    public const int MaxMonthsAhead = 1;

    /// <summary>
    /// One due per active contract of the period: the contract's monthly rent plus the room's issued utility invoice
    /// of that period (0 when none is issued yet, reported as a warning). The due date is the contract's payment day of
    /// the following month, clamped to the month's last day. Contracts that already have a due are skipped, so running
    /// it twice never bills twice; a run that would create nothing is refused with the reason.
    /// </summary>
    /// <exception cref="BusinessException">
    /// MSG02 / MSG03 for a missing, malformed or out-of-range period; NOT_FOUND for another owner's Mini-House;
    /// NO_CONTRACTS_IN_PERIOD when no active contract covers the period; DUES_ALREADY_GENERATED when every contract
    /// already has its due; NOTHING_TO_BILL when the remaining contracts have nothing to charge.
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
            throw BusinessException.NotFound("mini-house");     // BR-10: never reveal another owner's house
        }

        var end = start.AddMonths(1).AddDays(-1);
        var next = start.AddMonths(1);
        var candidates = await dueRepository.ListCandidatesAsync(actor.UserId, request.MiniHouseId, period, start, end, cancellationToken);
        if (candidates.Count == 0)
        {
            throw new BusinessException(ErrorKind.Conflict, "NO_CONTRACTS_IN_PERIOD",
                $"Không có hợp đồng nào đang hiệu lực trong kỳ {label}, nên không có khoản thu nào để tạo. "
                + "Hãy kiểm tra hợp đồng thuê (đã kích hoạt, thời hạn bao gồm kỳ này).", "period");
        }
        if (candidates.All(c => c.HasDue))
        {
            throw new BusinessException(ErrorKind.Conflict, "DUES_ALREADY_GENERATED",
                $"Tất cả {candidates.Count} hợp đồng đã có khoản thu kỳ {label}. Không tạo trùng khoản thu.", "period");
        }

        var skipped = new List<SkippedDueResponse>();
        var warnings = new List<string>();
        var created = new HashSet<Guid>();
        foreach (var c in candidates)
        {
            if (c.HasDue)
            {
                skipped.Add(new SkippedDueResponse(c.ContractNo, c.RoomCode, c.MiniHouseName, "Đã có khoản phải thu cho kỳ này."));
                continue;
            }
            var utility = c.InvoiceTotal ?? 0;
            if (c.MonthlyRent + utility <= 0)
            {
                skipped.Add(new SkippedDueResponse(c.ContractNo, c.RoomCode, c.MiniHouseName, "Không có tiền thuê hoặc hóa đơn để thu."));
                continue;
            }
            if (c.InvoiceId is null)
            {
                warnings.Add($"Phòng {c.RoomCode} ({c.MiniHouseName}): chưa có hóa đơn điện nước kỳ {label}, khoản thu chỉ gồm tiền thuê.");
            }
            var day = Math.Clamp(c.PaymentDueDay, 1, DateTime.DaysInMonth(next.Year, next.Month));
            var dueDate = new DateOnly(next.Year, next.Month, day);
            if (dueDate < access.Today)
            {
                warnings.Add($"Phòng {c.RoomCode} ({c.MiniHouseName}): hạn thanh toán {dueDate:dd/MM/yyyy} đã qua, khoản thu được ghi nhận là quá hạn.");
            }
            var due = new MonthlyDue(Guid.NewGuid(), c.ContractId, c.InvoiceId, period, c.MonthlyRent, utility, 0, dueDate, access.Now);
            await dueRepository.AddAsync(due, cancellationToken);
            created.Add(due.Id);
        }
        if (created.Count == 0)
        {
            throw new BusinessException(ErrorKind.Conflict, "NOTHING_TO_BILL",
                $"Không tạo được khoản thu nào cho kỳ {label}: các hợp đồng còn lại không có tiền thuê hoặc hóa đơn để thu.", "period");
        }
        foreach (var id in created)
        {
            await access.AuditAsync(actor, PaymentAuditAction.GenerateDues, nameof(MonthlyDue), id, $"Period {period}.", cancellationToken);
        }
        await access.SaveAsync(cancellationToken);
        // A past period becomes overdue right away; the monitor updates the status (and tells resident and owner once).
        await access.RefreshAsync(scope, cancellationToken);

        var rows = (await dueRepository.ListRowsAsync(scope, new MonthlyDueFilter(period, null, request.MiniHouseId), cancellationToken))
            .Where(r => created.Contains(r.Id))
            .ToList();
        foreach (var row in rows)
        {
            await access.NotifyResidentAsync(row, $"Khoản phải thu kỳ {Label(start)}",
                $"Phòng {row.RoomCode} ({row.MiniHouseName}): {PaymentRules.Money(row.TotalAmount)}, hạn thanh toán {row.DueDate:dd/MM/yyyy}. "
                + await access.PaymentInstructionAsync(row, cancellationToken),
                cancellationToken);
        }
        return new GenerateDuesResponse(period, rows.Count, rows.Select(r => PaymentMapping.ToResponse(r, access.Today)).ToList(), skipped, warnings);
    }

    /// <summary>Required <c>yyyy-MM</c> period within <see cref="MaxMonthsBack"/> months back and <see cref="MaxMonthsAhead"/> ahead.</summary>
    private static DateOnly ParsePeriod(string? value, DateOnly current)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new BusinessException(ErrorKind.Validation, "MSG02", "Vui lòng chọn kỳ thu.", "period");
        }
        if (!DateOnly.TryParseExact(value.Trim() + "-01", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var start))
        {
            throw PaymentRules.Invalid("period", "Kỳ thu không hợp lệ (định dạng tháng/năm).");
        }
        var first = current.AddMonths(-MaxMonthsBack);
        var last = current.AddMonths(MaxMonthsAhead);
        if (start < first || start > last)
        {
            throw PaymentRules.Invalid("period", $"Chỉ tạo được khoản thu từ kỳ {Label(first)} đến kỳ {Label(last)}.");
        }
        return start;
    }

    private static string Label(DateOnly month) => month.ToString("MM/yyyy", CultureInfo.InvariantCulture);
}
