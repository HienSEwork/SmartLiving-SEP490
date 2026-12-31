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

    /// <summary>The price agreed on an assignment: its latest approved quote, or null.</summary>
    public static MaintenanceVisit.ApprovedPrice? LatestApproved(IEnumerable<MaintenanceQuoteRow> quotes, Guid assignmentId) =>
        quotes.Where(q => q.AssignmentId == assignmentId && q.Status == QuoteStatus.Approved).MaxBy(q => q.DecidedAt) is { } q
            ? new(q.ResidentConsent, q.DecidedAt, q.ConsentRequestedAt, q.ResidentRespondedAt)
            : null;

    /// <summary>
    /// When the owner required a quote, work can start only after one was approved: QUOTE_REQUIRED if none was sent,
    /// QUOTE_NOT_APPROVED while the latest is waiting for the owner or was rejected.
    /// </summary>
    /// BR-38: whether a quote was required or not, the latest approved quote whose resident share waits for the resident
    /// (or was refused and not settled by the owner yet) blocks the work: RESIDENT_CONSENT_PENDING.
    public async Task EnsureApprovedWhenRequiredAsync(Guid assignmentId, bool quoteRequired, CancellationToken cancellationToken)
    {
        var quotes = await quoteRepository.FindAsync(q => q.AssignmentId == assignmentId, cancellationToken);
        var latestApproved = quotes.Where(q => q.Status == QuoteStatus.Approved).MaxBy(q => q.DecidedAt);
        if (latestApproved is not null && ResidentConsent.BlocksWork(latestApproved.ResidentConsent))
        {
            throw new BusinessException(ErrorKind.Conflict, "RESIDENT_CONSENT_PENDING",
                "The resident has not agreed to pay their part of the quote yet. Wait until the owner tells you to start.");
        }
        if (!quoteRequired)
        {
            return;
        }
        if (latestApproved is not null)
        {
            return;
        }
        throw quotes.Any(q => q.Status is QuoteStatus.Pending or QuoteStatus.Rejected)
            ? new BusinessException(ErrorKind.Conflict, "QUOTE_NOT_APPROVED",
                "The owner has not approved your quote yet. Wait for the decision or send a new quote.")
            : new BusinessException(ErrorKind.Conflict, "QUOTE_REQUIRED",
                "The owner requires an approved quote before the repair. Send a quote first.");
    }

    /// <summary>
    /// BR-38: a newer approved quote of the same assignment replaces an older one, so only the latest approved quote can
    /// still wait for the resident or the owner. INVALID_STATUS otherwise.
    /// </summary>
    public async Task EnsureLatestApprovedAsync(MaintenanceQuote quote, CancellationToken cancellationToken)
    {
        var approved = await quoteRepository.FindAsync(q => q.AssignmentId == quote.AssignmentId && q.Status == QuoteStatus.Approved,
            cancellationToken);
        if (approved.MaxBy(q => q.DecidedAt)?.Id != quote.Id)
        {
            throw new BusinessException(ErrorKind.Conflict, "INVALID_STATUS",
                "A newer approved quote replaced this one. Reload the request.");
        }
    }

    /// <summary>An undecided quote lapses when its assignment is completed (repaired or not), reassigned or cancelled.</summary>
    public async Task CancelPendingAsync(Guid assignmentId, DateTime now, CancellationToken cancellationToken)
    {
        var pending = await quoteRepository.GetPendingForAssignmentAsync(assignmentId, cancellationToken);
        pending?.Cancel(now);
    }
}
