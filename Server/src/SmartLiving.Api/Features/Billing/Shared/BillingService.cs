using System.Globalization;
using Microsoft.EntityFrameworkCore;
using SmartLiving.Api.Common;
using SmartLiving.Api.Features.Notifications;
using SmartLiving.Domain.Constants;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Billing;

/// <summary>Audit actions of FE-09 (AuditLogs.Action).</summary>
public static class BillingAuditAction
{
    public const string ConfigureRate = "ConfigureUtilityRate";
    public const string GenerateBill = "GenerateUtilityBill";
    public const string VoidBill = "VoidUtilityBill";
}

/// <summary>
/// FE-09 support shared by the utility billing use cases: the caller's scope (BR-05), the charge plans of a period
/// (UC-41 / UC-42), issuing a bill (UC-43), audit, saving, and the notification to the residents, sent after the bill
/// is committed and never undoing it (CR12).
/// </summary>
public sealed partial class BillingService(
    IInvoiceRepository invoices,
    IInvoiceItemRepository items,
    IUtilityTariffRepository tariffs,
    IAuditLogRepository auditLogs,
    INotificationService notifications,
    IUnitOfWork unitOfWork,
    IHttpContextAccessor httpContextAccessor,
    TimeProvider clock,
    ILogger<BillingService> logger)
{
    public const string ReferenceType = "Invoice";
    private const int MaxCorrelationIdLength = 64;

    public DateTime Now => clock.GetUtcNow().UtcDateTime;

    public DateOnly Today => DateOnly.FromDateTime(Now);

    /// <summary>An owner sees the bills of their Mini-Houses, a resident their own; other roles are denied.</summary>
    public static BillingScope ScopeOf(Actor actor) => actor.Role switch
    {
        AppRoles.Owner => new BillingScope(actor.UserId, null),
        AppRoles.Resident => new BillingScope(null, actor.UserId),
        _ => throw new BusinessException(ErrorKind.Forbidden, "MSG10", "Bạn không có quyền thực hiện thao tác này."),
    };

    /// <summary>The charge plan of every room of the owner (optionally one house or room) for the period.</summary>
    public async Task<IReadOnlyList<ChargePlan>> PlanAsync(Guid ownerId, string period, DateOnly start, DateOnly end, Guid? miniHouseId,
        Guid? roomId, CancellationToken cancellationToken)
    {
        var rooms = await invoices.ListBillingRoomsAsync(ownerId, miniHouseId, roomId, period, start, end, cancellationToken);
        if (rooms.Count == 0)
        {
            return [];
        }
        var roomIds = rooms.Select(r => r.RoomId).Concat(rooms.SelectMany(r => r.TransfersIn.Select(t => t.RoomId))).Distinct().ToList();
        var houseIds = rooms.Select(r => r.MiniHouseId).Concat(rooms.SelectMany(r => r.TransfersIn.Select(t => t.MiniHouseId))).Distinct().ToList();
        var periodReadings = (await invoices.ListUnbilledReadingsAsync(roomIds, period, cancellationToken)).ToLookup(m => m.RoomId);
        var rates = (await tariffs.ListForMiniHousesAsync(houseIds, cancellationToken)).ToLookup(t => t.MiniHouseId);
        return rooms.Select(r => UtilityCharges.Plan(r, period, periodReadings, rates)).ToList();
    }

    /// <summary>
    /// UC-43: issues the bill of a ready plan to the room representative, due on the contract's payment day of the next
    /// month, and locks its readings (BR-27). Added to the unit of work; the caller saves.
    /// </summary>
    public async Task<Invoice> IssueAsync(ChargePlan plan, string period, Actor actor, CancellationToken cancellationToken)
    {
        var next = DateOnly.ParseExact(period + "-01", "yyyy-MM-dd", CultureInfo.InvariantCulture).AddMonths(1);
        var day = Math.Clamp(plan.Room.PaymentDueDay ?? BillingRules.DefaultDueDay, 1, DateTime.DaysInMonth(next.Year, next.Month));
        var id = Guid.NewGuid();
        var invoice = new Invoice(id, $"HDDN-{period.Replace("-", string.Empty, StringComparison.Ordinal)}-{id.ToString("N")[..8].ToUpperInvariant()}",
            plan.Room.RoomId, plan.Room.RecipientOccupancyId, period, new DateOnly(next.Year, next.Month, day), actor.UserId, Now);
        foreach (var line in plan.Lines)
        {
            var type = line.Reading.UtilityType == UtilityType.Water ? InvoiceItemType.Water : InvoiceItemType.Electricity;
            await items.AddAsync(new InvoiceItem(Guid.NewGuid(), id, line.Reading.Id, type, UtilityCharges.Description(line),
                line.Reading.Consumption, line.Tariff.UnitPrice), cancellationToken);
        }
        foreach (var reading in plan.Locked)
        {
            reading.MarkBilled();
        }
        invoice.Issue(plan.Total, Now);
        await invoices.AddAsync(invoice, cancellationToken);
        await AuditAsync(actor, BillingAuditAction.GenerateBill, nameof(Invoice), id,
            string.Create(CultureInfo.InvariantCulture, $"{plan.Room.RoomCode} {period}: {plan.Total:0} VND, {plan.Lines.Count} line(s)."),
            cancellationToken);
        return invoice;
    }

    /// <summary>Tells the residents of the room that their bill is issued (in-app / push per preferences). Failures are logged only.</summary>
    public async Task NotifyIssuedAsync(ChargePlan plan, Invoice invoice, CancellationToken cancellationToken)
    {
        foreach (var userId in plan.Room.OccupantUserIds)
        {
            try
            {
                await notifications.NotifyAsync(userId, NotificationType.Bill, $"Hóa đơn điện nước kỳ {BillingRules.PeriodLabel(invoice.PeriodMonth)}",
                    $"Phòng {plan.Room.RoomCode} ({plan.Room.MiniHouseName}): {BillingRules.Money(invoice.TotalAmount)}, "
                    + $"hạn thanh toán {invoice.DueDate:dd/MM/yyyy}. Tiền điện nước được thu cùng tiền phòng trong khoản thu hằng tháng.",
                    ReferenceType, invoice.Id, cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                LogNotifyFailed(logger, exception, invoice.Id);
            }
        }
    }

    /// <summary>Tells the residents of the room that a bill was cancelled and why. Failures are logged only.</summary>
    public async Task NotifyVoidedAsync(InvoiceRow row, string reason, CancellationToken cancellationToken)
    {
        foreach (var userId in await invoices.ListOccupantUserIdsAsync(row.RoomId, cancellationToken))
        {
            try
            {
                await notifications.NotifyAsync(userId, NotificationType.Bill, $"Hóa đơn điện nước kỳ {BillingRules.PeriodLabel(row.PeriodMonth)} đã được hủy",
                    $"Hóa đơn {row.InvoiceNo} ({BillingRules.Money(row.TotalAmount)}) của phòng {row.RoomCode} đã được hủy. Lý do: {reason}. "
                    + "Chủ nhà sẽ lập lại hóa đơn đúng.", ReferenceType, row.Id, cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                LogNotifyFailed(logger, exception, row.Id);
            }
        }
    }

    /// <summary>Bills with their lines, for the responses.</summary>
    public async Task<IReadOnlyList<InvoiceResponse>> ResponsesAsync(IReadOnlyList<InvoiceRow> rows, CancellationToken cancellationToken)
    {
        var lines = (await invoices.ListLinesAsync(rows.Select(r => r.Id).ToList(), cancellationToken)).ToLookup(l => l.InvoiceId);
        return rows.Select(r => new InvoiceResponse(r.Id, r.InvoiceNo, r.RoomId, r.RoomCode, r.MiniHouseId, r.MiniHouseName, r.ResidentName,
                r.PeriodMonth, r.TotalAmount, r.DueDate, r.Status, r.IssuedAt,
                lines[r.Id].Select(l => new InvoiceLineResponse(l.ItemType, l.Description, l.PeriodMonth, l.PreviousIndex, l.CurrentIndex,
                    l.Quantity, BillingRules.Unit(l.ItemType), l.UnitPrice, l.Amount)).ToList()))
            .ToList();
    }

    /// <summary>A plan as the UC-41 preview.</summary>
    public static RoomChargeResponse ToResponse(ChargePlan plan, string period) =>
        new(plan.Room.RoomId, plan.Room.RoomCode, plan.Room.MiniHouseId, plan.Room.MiniHouseName, plan.Room.RecipientName, period,
            plan.Status, plan.Reason,
            plan.Lines.Select(l => new InvoiceLineResponse(l.Reading.UtilityType, UtilityCharges.Description(l), l.Reading.PeriodMonth,
                l.Reading.PreviousIndex, l.Reading.CurrentIndex, l.Reading.Consumption, BillingRules.Unit(l.Reading.UtilityType),
                l.Tariff.UnitPrice, l.Amount)).ToList(),
            plan.Total, plan.Room.InvoiceId, plan.Room.InvoiceNo);

    /// <summary>Adds an audit entry (BR-44) saved with the use case's unit of work.</summary>
    public Task AuditAsync(Actor actor, string action, string entityName, Guid entityId, string detail, CancellationToken cancellationToken)
    {
        var http = httpContextAccessor.HttpContext;
        var correlationId = http?.TraceIdentifier is { Length: > MaxCorrelationIdLength } id ? id[..MaxCorrelationIdLength] : http?.TraceIdentifier;
        return auditLogs.AddAsync(new AuditLog(Guid.NewGuid(), actor.UserId, action, entityName, entityId.ToString(), detail,
            http?.Connection.RemoteIpAddress?.ToString(), correlationId, Now), cancellationToken);
    }

    /// <summary>Commits; a bill issued meanwhile for the same room and period (BR-30) becomes MSG04.</summary>
    public async Task SaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (IsDuplicate(exception))
        {
            throw BillingRules.Conflict("MSG04", "Phòng đã có hóa đơn điện nước cho kỳ này (vừa được tạo bởi người khác). Vui lòng tải lại.");
        }
    }

    private static bool IsDuplicate(DbUpdateException exception)
    {
        var message = exception.InnerException?.Message ?? string.Empty;
        return message.Contains("duplicate key", StringComparison.OrdinalIgnoreCase)
               || message.Contains("UNIQUE constraint", StringComparison.OrdinalIgnoreCase);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Utility bill notification for invoice {InvoiceId} could not be delivered.")]
    private static partial void LogNotifyFailed(ILogger logger, Exception exception, Guid invoiceId);
}
