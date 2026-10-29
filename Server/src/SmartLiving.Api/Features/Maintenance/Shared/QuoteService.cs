using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Maintenance;

/// <summary>Quote rules shared by the FE-11 / FE-12 use cases (agree the price before the repair).</summary>
public sealed class QuoteService(IMaintenanceQuoteRepository quoteRepository)
{
    public const decimal MaxAmount = 1_000_000_000_000m;

    /// <summary>An amount in VND; missing means 0, negative or absurdly large is MSG03.</summary>
    public static decimal Amount(decimal? value, string field) =>
        value is null ? 0m : value is < 0 or > MaxAmount ? throw MaintenanceRules.Invalid(field) : value.Value;

    /// <summary>
    /// When the owner required a quote, work can start only after one was approved: QUOTE_REQUIRED if none was sent,
    /// QUOTE_NOT_APPROVED while the latest is waiting for the owner or was rejected.
    /// </summary>
    public async Task EnsureApprovedWhenRequiredAsync(Guid assignmentId, bool quoteRequired, CancellationToken cancellationToken)
    {
        if (!quoteRequired)
        {
            return;
        }
        var quotes = await quoteRepository.FindAsync(q => q.AssignmentId == assignmentId, cancellationToken);
        if (quotes.Any(q => q.Status == QuoteStatus.Approved))
        {
            return;
        }
        throw quotes.Any(q => q.Status is QuoteStatus.Pending or QuoteStatus.Rejected)
            ? new BusinessException(ErrorKind.Conflict, "QUOTE_NOT_APPROVED",
                "The owner has not approved your quote yet. Wait for the decision or send a new quote.")
            : new BusinessException(ErrorKind.Conflict, "QUOTE_REQUIRED",
                "The owner requires an approved quote before the repair. Send a quote first.");
    }

    /// <summary>An undecided quote lapses when its assignment is reassigned or cancelled.</summary>
    public async Task CancelPendingAsync(Guid assignmentId, DateTime now, CancellationToken cancellationToken)
    {
        var pending = await quoteRepository.GetPendingForAssignmentAsync(assignmentId, cancellationToken);
        pending?.Cancel(now);
    }
}
