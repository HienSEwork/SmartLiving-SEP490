namespace SmartLiving.Domain.Entities;

/// <summary>
/// What the technician comes for. Work that needs a quote first has an inspection appointment; once the price is settled
/// the owner sets the repair date. Nothing is stored: both follow from the appointment and the latest approved quote.
/// </summary>
public static class MaintenanceVisit
{
    public const string Inspection = "Inspection";
    public const string Repair = "Repair";

    /// <summary>The latest approved quote of an assignment, as far as its answers matter here.</summary>
    public sealed record ApprovedPrice(string Consent, DateTime? DecidedAt, DateTime? AskedAt, DateTime? AnsweredAt)
    {
        public bool IsSettled => !ResidentConsent.BlocksWork(Consent);

        /// <summary>Urgent work the owner let start before asking the resident: no new date is needed.</summary>
        public bool StartsNow => Consent == ResidentConsent.OwnerDecided && AskedAt is null;

        public DateTime? SettledAt => new[]
        {
            DecidedAt, AnsweredAt,
            // Not answered: the owner could decide alone only after the waiting time.
            Consent == ResidentConsent.OwnerDecided && AnsweredAt is null ? AskedAt?.AddDays(MaintenanceQuote.ConsentWaitDays) : AskedAt,
        }.Max();
    }

    /// <summary>
    /// The price is settled but the appointment was before that, so nobody knows when the repair is. An appointment still
    /// ahead when the price was settled serves as the repair date. It never blocks the technician, who may still be there.
    /// </summary>
    public static bool NeedsRepairDate(string? progress, DateTime? scheduledAt, ApprovedPrice? price) =>
        progress == TaskProgress.Accepted && price is { IsSettled: true, StartsNow: false }
        && (scheduledAt is null || scheduledAt <= price.SettledAt);

    public static string PurposeOf(bool quoteRequired, string? progress, DateTime? scheduledAt, ApprovedPrice? price) =>
        quoteRequired && (price is not { IsSettled: true } || NeedsRepairDate(progress, scheduledAt, price)) ? Inspection : Repair;
}
