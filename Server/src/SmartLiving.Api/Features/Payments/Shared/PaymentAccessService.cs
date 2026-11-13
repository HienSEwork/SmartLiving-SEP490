using Microsoft.EntityFrameworkCore;
using SmartLiving.Api.Common;
using SmartLiving.Api.Features.Notifications;
using SmartLiving.Domain.Constants;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Payments;

/// <summary>Audit actions of FE-23 (AuditLogs.Action).</summary>
public static class PaymentAuditAction
{
    public const string RecordPayment = "RecordPayment";
    public const string ConfirmPayment = "ConfirmPayment";
    public const string RejectPayment = "RejectPayment";
    public const string GenerateDues = "GenerateDues";
    public const string AddDueUtilities = "AddDueUtilities";
    public const string DeleteDue = "DeleteDue";
    public const string RemindDue = "RemindDue";
    public const string UpdatePaymentAccount = "UpdatePaymentAccount";
}

/// <summary>
/// FE-23 support shared by the payment use cases: the caller's data scope (BR-05), the due monitor (overdue
/// status, "due soon" reminder), saving with concurrency control and the notifications, which are sent after
/// the business change is committed and never undo it (CR12).
/// </summary>
public sealed partial class PaymentAccessService(
    IMonthlyDueRepository dueRepository,
    IPaymentRepository paymentRepository,
    IPaymentAccountRepository accountRepository,
    IMaintenanceChargeRepository charges,
    IAuditLogRepository auditLogRepository,
    IHttpContextAccessor httpContextAccessor,
    INotificationService notifications,
    IUnitOfWork unitOfWork,
    TimeProvider clock,
    ILogger<PaymentAccessService> logger)
{
    private const int MaxCorrelationIdLength = 64;

    public DateTime Now => clock.GetUtcNow().UtcDateTime;

    public DateOnly Today => DateOnly.FromDateTime(Now);

    /// <summary>An owner sees the dues of their Mini-Houses, a resident their own dues; other roles are denied.</summary>
    public static PaymentScope ScopeOf(Actor actor) => actor.Role switch
    {
        AppRoles.Owner => new PaymentScope(actor.UserId, null),
        AppRoles.Resident => new PaymentScope(null, actor.UserId),
        _ => throw new BusinessException(ErrorKind.Forbidden, "MSG10", "You do not have permission to perform this action."),
    };

    /// <summary>
    /// Due monitor, run whenever dues are read or paid: moves open dues past their due date to Overdue (resident and owner are told once), and reminds the resident once when a due is
    /// <see cref="PaymentRules.ReminderDays"/> days or less away.
    /// </summary>
    public async Task RefreshAsync(PaymentScope scope, CancellationToken cancellationToken)
    {
        var open = await dueRepository.ListOpenAsync(scope, cancellationToken);
        if (open.Count == 0)
        {
            return;
        }
        var rows = (await dueRepository.ListRowsAsync(scope, new MonthlyDueFilter(null, null, null), cancellationToken))
            .ToDictionary(r => r.Id);

        var becameOverdue = new List<Guid>();
        var remind = new List<Guid>();
        var changed = false;
        foreach (var due in open)
        {
            if (!rows.ContainsKey(due.Id))
            {
                continue;
            }
            var previous = due.Status;
            if (due.RefreshStatus(Today, Now))
            {
                becameOverdue.Add(due.Id);
            }
            changed |= due.Status != previous;
            var daysLeft = due.DueDate.DayNumber - Today.DayNumber;
            if (due.ReminderSentAt is null && due.Status != MonthlyDueStatus.Overdue && due.Outstanding() > 0
                && daysLeft is >= 0 and <= PaymentRules.ReminderDays)
            {
                due.MarkReminderSent(Now);
                remind.Add(due.Id);
                changed = true;
            }
        }
        if (!changed)
        {
            return;
        }
        await SaveAsync(cancellationToken);

        foreach (var id in becameOverdue)
        {
            var row = await GetDueRowAsync(scope, id, cancellationToken);
            var owed = PaymentRules.Money(row.TotalAmount - row.PaidAmount);
            await NotifyResidentAsync(row, "Khoản thanh toán quá hạn",
                $"Kỳ {row.PeriodMonth}, phòng {row.RoomCode} ({row.MiniHouseName}) đã quá hạn {row.DueDate:dd/MM/yyyy}. Số tiền còn nợ: {owed}. "
                + "Vui lòng thanh toán hoặc liên hệ chủ nhà. " + await PaymentInstructionAsync(row, cancellationToken),
                cancellationToken);
            await NotifyOwnerAsync(row, "Có khoản thanh toán quá hạn",
                $"Phòng {row.RoomCode} ({row.MiniHouseName}) – {row.ResidentName}: kỳ {row.PeriodMonth} quá hạn {row.DueDate:dd/MM/yyyy}, còn nợ {owed}.",
                cancellationToken);
        }
        foreach (var id in remind)
        {
            var row = await GetDueRowAsync(scope, id, cancellationToken);
            await NotifyResidentAsync(row, "Sắp đến hạn thanh toán",
                $"Kỳ {row.PeriodMonth}, phòng {row.RoomCode}: còn {PaymentRules.Money(row.TotalAmount - row.PaidAmount)} cần thanh toán trước {row.DueDate:dd/MM/yyyy}. "
                + await PaymentInstructionAsync(row, cancellationToken),
                cancellationToken);
        }
    }

    /// <summary>
    /// How to pay, appended to the reminders: the Mini-House's bank account when the owner has set one, and the
    /// transfer description that identifies the due.
    /// </summary>
    public async Task<string> PaymentInstructionAsync(MonthlyDueRow row, CancellationToken cancellationToken)
    {
        var account = await accountRepository.FindForMiniHouseAsync(row.MiniHouseId, cancellationToken);
        if (account is null)
        {
            return "Chủ nhà chưa cài tài khoản nhận tiền, vui lòng hỏi chủ nhà trước khi chuyển khoản.";
        }
        return $"Chuyển khoản tới {PaymentMapping.AccountText(account)}. Nội dung chuyển khoản: {PaymentMapping.TransferNote(row)}. "
            + "Chỉ chuyển vào đúng tài khoản này và kiểm tra tên chủ tài khoản trước khi chuyển. "
            + "Sau khi chuyển, gửi ảnh biên lai hoặc mã giao dịch để chủ nhà xác nhận.";
    }

    public async Task<bool> HasAccountAsync(Guid miniHouseId, CancellationToken cancellationToken) =>
        await accountRepository.FindForMiniHouseAsync(miniHouseId, cancellationToken) is not null;

    public async Task<MonthlyDueRow> GetDueRowAsync(PaymentScope scope, Guid id, CancellationToken cancellationToken) =>
        await dueRepository.GetRowAsync(scope, id, cancellationToken) ?? throw BusinessException.NotFound("monthly due");

    public async Task<PaymentRow> GetPaymentRowAsync(PaymentScope scope, Guid id, CancellationToken cancellationToken) =>
        await paymentRepository.GetRowAsync(scope, id, cancellationToken) ?? throw BusinessException.NotFound("payment");

    /// <summary>The due with all its payments, newest first, and the bank account the resident transfers to.</summary>
    public async Task<DueDetailResponse> BuildDetailAsync(PaymentScope scope, Guid dueId, CancellationToken cancellationToken)
    {
        var row = await GetDueRowAsync(scope, dueId, cancellationToken);
        var payments = await paymentRepository.ListRowsAsync(scope, new PaymentFilter(dueId, null, null, null), cancellationToken);
        var account = await accountRepository.FindForMiniHouseAsync(row.MiniHouseId, cancellationToken);
        var lines = await dueRepository.ListUtilityLinesAsync(dueId, cancellationToken);
        return new DueDetailResponse(PaymentMapping.ToResponse(row, Today), payments.Select(PaymentMapping.ToResponse).ToList(),
            account is null ? null : PaymentMapping.ToResponse(row.MiniHouseId, row.MiniHouseName, account),
            lines.Select(l => new UtilityLineResponse(l.ItemType, l.Description, l.PeriodMonth, l.PreviousIndex, l.CurrentIndex,
                l.Quantity, l.UnitPrice, l.Amount)).ToList());
    }

    /// <summary>
    /// A due paid in full also settles the utility bill it charges (the resident's bill shows it as paid) and the repair
    /// costs billed on it (FE-13).
    /// </summary>
    public async Task SettleInvoiceAsync(MonthlyDue due, CancellationToken cancellationToken)
    {
        if (due.Status != MonthlyDueStatus.Paid)
        {
            return;
        }
        if (due.InvoiceId is { } invoiceId && await dueRepository.FindInvoiceAsync(invoiceId, cancellationToken) is { } invoice)
        {
            invoice.MarkPaid(Now);
        }
        // Repair costs billed on this due (FE-13) are collected with it.
        await charges.CollectAsync(due.Id, Now, cancellationToken);
    }

    /// <summary>Adds an audit entry (BR-44) saved with the use case's own unit of work, so it commits with the change.</summary>
    public Task AuditAsync(Actor actor, string action, string entityName, Guid entityId, string? detail, CancellationToken cancellationToken)
    {
        var http = httpContextAccessor.HttpContext;
        var correlationId = http?.TraceIdentifier is { Length: > MaxCorrelationIdLength } id ? id[..MaxCorrelationIdLength] : http?.TraceIdentifier;
        return auditLogRepository.AddAsync(new AuditLog(Guid.NewGuid(), actor.UserId, action, entityName, entityId.ToString(), detail,
            http?.Connection.RemoteIpAddress?.ToString(), correlationId, Now), cancellationToken);
    }

    /// <summary>Commits; a concurrent change of the same due or payment (RowVersion) becomes 409.</summary>
    public async Task SaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new BusinessException(ErrorKind.Conflict, "CONCURRENCY_CONFLICT",
                "The payment record was changed by someone else. Please reload and try again.");
        }
    }

    /// <summary>Notifies the resident responsible for the due (skipped when the resident has no login).</summary>
    public Task NotifyResidentAsync(MonthlyDueRow due, string title, string content, CancellationToken cancellationToken) =>
        due.ResidentUserId is { } userId ? NotifyAsync(userId, due.Id, title, content, cancellationToken) : Task.CompletedTask;

    /// <summary>Notifies the owner of the due's Mini-House.</summary>
    public Task NotifyOwnerAsync(MonthlyDueRow due, string title, string content, CancellationToken cancellationToken) =>
        NotifyAsync(due.OwnerId, due.Id, title, content, cancellationToken);

    /// <summary>In-app and push per the recipient's preferences (FE-19). A delivery failure is logged, never thrown.</summary>
    private async Task NotifyAsync(Guid userId, Guid dueId, string title, string content, CancellationToken cancellationToken)
    {
        try
        {
            await notifications.NotifyAsync(userId, NotificationType.Payment, title, content, "MonthlyDue", dueId, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogNotifyFailed(logger, exception, dueId);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Payment notification for monthly due {DueId} could not be delivered.")]
    private static partial void LogNotifyFailed(ILogger logger, Exception exception, Guid dueId);
}
