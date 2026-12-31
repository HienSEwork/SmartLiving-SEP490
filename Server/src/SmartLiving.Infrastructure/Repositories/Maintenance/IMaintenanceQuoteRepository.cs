using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

/// <summary>FE-11/FE-12 data access for <see cref="MaintenanceQuote"/>.</summary>
public interface IMaintenanceQuoteRepository : IGenericRepository<MaintenanceQuote>
{
    /// <summary>Quotes of the request, oldest first, with the names of the submitting technician and the deciding owner (not tracked).</summary>
    Task<IReadOnlyList<MaintenanceQuoteRow>> ListForRequestAsync(Guid requestId, CancellationToken cancellationToken);

    /// <summary>Tracked pending quote of the assignment, or null.</summary>
    Task<MaintenanceQuote?> GetPendingForAssignmentAsync(Guid assignmentId, CancellationToken cancellationToken);
}

public sealed record MaintenanceQuoteRow(
    Guid Id, Guid AssignmentId, Guid RequestId, decimal MaterialCost, decimal LaborCost, decimal TotalCost, string Note,
    string Status, Guid SubmittedBy, string SubmittedByName, DateTime SubmittedAt, Guid? DecidedBy, string? DecidedByName,
    DateTime? DecidedAt, string? DecisionNote, string? CostParty = null, decimal? ResidentShare = null,
    string ResidentConsent = "NotNeeded", DateTime? ConsentRequestedAt = null, string? ResidentNote = null,
    DateTime? ResidentRespondedAt = null, int ConsentRevisions = 0);
