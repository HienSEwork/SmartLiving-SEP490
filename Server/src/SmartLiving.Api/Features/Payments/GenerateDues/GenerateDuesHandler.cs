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
    /// of that period (0 when none is issued yet). The due date is the contract's payment day of the following month,
    /// clamped to the month's last day. Contracts that already have a due are skipped, so running it twice is safe.
    /// </summary>
    /// <exception cref="BusinessException">MSG02 / MSG03 for a missing or out-of-range period, NOT_FOUND for another owner's Mini-House.</exception>
    public async Task<GenerateDuesResponse> HandleAsync(Actor actor, GenerateDuesRequest request, CancellationToken cancellationToken)
    {
        var scope = PaymentAccessService.ScopeOf(actor);
        var period = PaymentRules.Period(request.Period) ?? throw PaymentRules.Required("period", "Billing period");
        var start = DateOnly.ParseExact(period + "-01", "yyyy-MM-dd", CultureInfo.InvariantCulture);
        var current = new DateOnly(access.Today.Year, access.Today.Month, 1);
        if (start < current.AddMonths(-MaxMonthsBack) || start > current.AddMonths(MaxMonthsAhead))
        {
            throw PaymentRules.Invalid("period",
                $"The period must be between {current.AddMonths(-MaxMonthsBack):yyyy-MM} and {current.AddMonths(MaxMonthsAhead):yyyy-MM}.");
        }
        if (request.MiniHouseId is { } houseId
            && !await dueRepository.IsActiveMiniHouseOfOwnerAsync(actor.UserId, houseId, cancellationToken))
        {
            throw BusinessException.NotFound("mini-house");     // BR-10: never reveal another owner's house
        }

        var end = start.AddMonths(1).AddDays(-1);
        var next = start.AddMonths(1);
        var candidates = await dueRepository.ListCandidatesAsync(actor.UserId, request.MiniHouseId, period, start, end, cancellationToken);
        var skipped = new List<SkippedDueResponse>();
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
            var day = Math.Clamp(c.PaymentDueDay, 1, DateTime.DaysInMonth(next.Year, next.Month));
            var due = new MonthlyDue(Guid.NewGuid(), c.ContractId, c.InvoiceId, period, c.MonthlyRent, utility, 0,
                new DateOnly(next.Year, next.Month, day), access.Now);
            await dueRepository.AddAsync(due, cancellationToken);
            created.Add(due.Id);
        }
        if (created.Count == 0)
        {
            return new GenerateDuesResponse(period, 0, [], skipped);
        }
        foreach (var id in created)
        {
            await access.AuditAsync(actor, PaymentAuditAction.GenerateDues, nameof(MonthlyDue), id, $"Period {period}.", cancellationToken);
        }
        await access.SaveAsync(cancellationToken);

        var rows = (await dueRepository.ListRowsAsync(scope, new MonthlyDueFilter(period, null, request.MiniHouseId), cancellationToken))
            .Where(r => created.Contains(r.Id))
            .ToList();
        foreach (var row in rows)
        {
            await access.NotifyResidentAsync(row, $"Khoản phải thu kỳ {row.PeriodMonth}",
                $"Phòng {row.RoomCode} ({row.MiniHouseName}): {PaymentRules.Money(row.TotalAmount)}, hạn thanh toán {row.DueDate:dd/MM/yyyy}. "
                + await access.PaymentInstructionAsync(row, cancellationToken),
                cancellationToken);
        }
        return new GenerateDuesResponse(period, rows.Count, rows.Select(r => PaymentMapping.ToResponse(r, access.Today)).ToList(), skipped);
    }
}
