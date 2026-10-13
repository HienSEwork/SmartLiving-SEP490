using AutoMapper;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Technicians;

public sealed class GetMyTechnicianProfileHandler(
    ITechnicianRepository technicianRepository, IMaintenanceAssignmentRepository assignmentRepository, IMapper mapper)
{
    public async Task<TechnicianResponse> HandleAsync(Actor actor, CancellationToken cancellationToken)
    {
        var technician = await technicianRepository.GetByUserIdAsync(actor.UserId, cancellationToken)
                         ?? throw BusinessException.NotFound("technician profile");
        var open = await assignmentRepository.CountOpenByTechnicianAsync([technician.Id], cancellationToken);
        return mapper.Map<TechnicianResponse>(technician) with { OpenTaskCount = open.GetValueOrDefault(technician.Id) };
    }
}
