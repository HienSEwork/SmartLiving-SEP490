using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Api.Features.Administration;

/// <summary>An action code found in the audit log, the kind of record it targets and how many entries it has.</summary>
public sealed record AuditActionResponse(string Action, string EntityName, int Count);

/// <summary>
/// UC-96 filter options: every action code that occurs in the audit log, so the filter offers the codes of all
/// features (whatever their spelling) instead of a hard-coded list.
/// </summary>
public sealed class ListAuditActionsHandler(SmartLivingDbContext context)
{
    public async Task<IReadOnlyList<AuditActionResponse>> HandleAsync(CancellationToken cancellationToken)
    {
        var rows = await context.Set<AuditLog>().AsNoTracking()
            .GroupBy(l => l.Action)
            .Select(g => new { Action = g.Key, EntityName = g.Max(l => l.EntityName) ?? string.Empty, Count = g.Count() })
            .ToListAsync(cancellationToken);
        return rows.OrderBy(r => r.EntityName, StringComparer.Ordinal).ThenBy(r => r.Action, StringComparer.Ordinal)
            .Select(r => new AuditActionResponse(r.Action, r.EntityName, r.Count)).ToList();
    }
}
