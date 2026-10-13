using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Technicians;

public sealed class ListTechniciansHandler(ITechnicianRepository technicianRepository, TechnicianRosterService roster)
{
    public async Task<IReadOnlyList<TechnicianResponse>> HandleAsync(Actor actor, TechnicianQuery query, CancellationToken cancellationToken)
    {
        var technicians = await technicianRepository.SearchAsync(new TechnicianFilter
        {
            OwnerId = actor.Role == AppRoles.Admin ? null : actor.UserId,
            Search = string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim(),
            Specialty = string.IsNullOrWhiteSpace(query.Specialty) ? null : query.Specialty.Trim(),
            Status = TechnicianRules.OneOf(query.Status, [ActiveStatus.Active, ActiveStatus.Inactive], "status"),
            Availability = TechnicianRules.OneOf(query.Availability, TechnicianAvailability.All, "availability"),
        }, cancellationToken);
        return await roster.WithOpenTaskCountsAsync(technicians, cancellationToken);
    }
}
