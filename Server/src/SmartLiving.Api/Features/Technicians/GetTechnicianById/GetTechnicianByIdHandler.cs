using SmartLiving.Api.Common;

namespace SmartLiving.Api.Features.Technicians;

public sealed class GetTechnicianByIdHandler(TechnicianRosterService roster)
{
    public Task<TechnicianDetailResponse> HandleAsync(Actor actor, Guid id, CancellationToken cancellationToken) =>
        roster.GetDetailAsync(actor, id, cancellationToken);
}
