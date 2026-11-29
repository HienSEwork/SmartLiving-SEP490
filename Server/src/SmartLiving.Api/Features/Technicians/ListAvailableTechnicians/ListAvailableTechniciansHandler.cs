using SmartLiving.Api.Common;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Technicians;

public sealed class ListAvailableTechniciansHandler(ITechnicianRepository technicianRepository, TechnicianRosterService roster)
{
    /// <summary>Active and available technicians of the owner, least busy first.</summary>
    public async Task<IReadOnlyList<TechnicianResponse>> HandleAsync(Actor actor, string? specialty, CancellationToken cancellationToken)
    {
        var technicians = await technicianRepository.SearchAsync(new TechnicianFilter
        {
            OwnerId = actor.UserId,
            Specialty = string.IsNullOrWhiteSpace(specialty) ? null : specialty.Trim(),
            Status = ActiveStatus.Active,
            Availability = TechnicianAvailability.Available,
            AccountActive = true,
        }, cancellationToken);
        var result = await roster.WithOpenTaskCountsAsync(technicians, cancellationToken);
        return result.OrderBy(t => t.OpenTaskCount).ThenBy(t => t.FullName, StringComparer.CurrentCulture).ToList();
    }
}
