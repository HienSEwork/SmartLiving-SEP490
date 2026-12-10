using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

public sealed class MaintenanceQuoteRepository(SmartLivingDbContext context)
    : GenericRepository<MaintenanceQuote>(context), IMaintenanceQuoteRepository
{
    public Task<MaintenanceQuote?> GetPendingForAssignmentAsync(Guid assignmentId, CancellationToken cancellationToken) =>
        Set.FirstOrDefaultAsync(q => q.AssignmentId == assignmentId && q.Status == QuoteStatus.Pending, cancellationToken);

    public async Task<IReadOnlyList<MaintenanceQuoteRow>> ListForRequestAsync(Guid requestId, CancellationToken cancellationToken)
    {
        var rows = await (
                from q in Set.AsNoTracking()
                join submitter in Context.Users on q.SubmittedBy equals submitter.Id
                join decider in Context.Users on q.DecidedBy equals (Guid?)decider.Id into deciders
                from decider in deciders.DefaultIfEmpty()
                where q.RequestId == requestId
                select new MaintenanceQuoteRow(q.Id, q.AssignmentId, q.RequestId, q.MaterialCost, q.LaborCost, q.TotalCost,
                    q.Note, q.Status, q.SubmittedBy, submitter.DisplayName, q.SubmittedAt, q.DecidedBy,
                    decider == null ? null : decider.DisplayName, q.DecidedAt, q.DecisionNote, q.CostParty, q.ResidentShare,
                    q.ResidentConsent, q.ConsentRequestedAt, q.ResidentNote, q.ResidentRespondedAt, q.ConsentRevisions))
            .ToListAsync(cancellationToken);
        return rows.OrderBy(r => r.SubmittedAt).ToList();
    }
}
