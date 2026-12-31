using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Api.Features.Residents;

/// <summary>UC-22 residents of the signed-in owner only (BR-05, BR-16), by name.</summary>
public sealed class ListResidentsHandler(SmartLivingDbContext context, ResidentService residents)
{
    public async Task<IReadOnlyList<ResidentResponse>> HandleAsync(ListResidentsQuery query, Guid ownerId, CancellationToken cancellationToken)
    {
        var rows = context.Set<Resident>().AsNoTracking().Where(r => r.OwnerId == ownerId);
        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            var status = query.Status.Trim();
            rows = rows.Where(r => r.Status == status);
        }
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            // %, _ and [ typed by the user are plain characters.
            var pattern = $"%{query.Search.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_").Replace("[", "\\[")}%";
            rows = rows.Where(r => EF.Functions.Like(r.FullName, pattern, "\\")
                || (r.Phone != null && EF.Functions.Like(r.Phone, pattern, "\\"))
                || EF.Functions.Like(r.IdentityNo, pattern, "\\"));
        }
        var list = await rows.OrderBy(r => r.FullName).ToListAsync(cancellationToken);
        return await residents.ToResponsesAsync(list, cancellationToken);
    }
}
