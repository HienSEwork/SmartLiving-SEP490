using SmartLiving.Api.Common;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Payments;

public sealed class RemindDueHandler(IMonthlyDueRepository dueRepository, PaymentAccessService access)
{
    /// <summary>
    /// Sends the resident a payment reminder with the amount, the due date and how to pay. At most one reminder per
    /// due every <see cref="PaymentRules.RemindCooldownHours"/> hours, so a resident is not flooded.
    /// </summary>
    /// <exception cref="BusinessException">
    /// NOT_FOUND outside the owner's Mini-Houses, DUE_ALREADY_PAID / DUE_CANCELLED for a closed due,
    /// RESIDENT_HAS_NO_ACCOUNT when the resident cannot receive notifications, ALREADY_REMINDED within the cooldown.
    /// </exception>
    public async Task<DueDetailResponse> HandleAsync(Actor actor, Guid dueId, CancellationToken cancellationToken)
    {
        var scope = PaymentAccessService.ScopeOf(actor);
        await access.RefreshAsync(scope, cancellationToken);
        var row = await access.GetDueRowAsync(scope, dueId, cancellationToken);
        var due = await dueRepository.GetByIdAsync(dueId, cancellationToken) ?? throw BusinessException.NotFound("monthly due");
        if (due.Status == MonthlyDueStatus.Cancelled || due.Outstanding() == 0)
        {
            throw PaymentRules.DueClosed(due);
        }
        RemindRules.EnsureCanRemind(row, due, access.Now);

        due.MarkReminded(access.Now);
        await access.AuditAsync(actor, PaymentAuditAction.RemindDue, nameof(MonthlyDue), due.Id, null, cancellationToken);
        await access.SaveAsync(cancellationToken);
        await RemindRules.NotifyAsync(access, row, cancellationToken);
        return await access.BuildDetailAsync(scope, dueId, cancellationToken);
    }
}
