using AutoMapper;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Technicians;

public sealed class UpdateMyAvailabilityHandler(
    ITechnicianRepository technicianRepository, IMaintenanceAssignmentRepository assignmentRepository,
    IUnitOfWork unitOfWork, IMapper mapper, TimeProvider clock)
{
    public async Task<TechnicianResponse> HandleAsync(Actor actor, UpdateAvailabilityRequest request, CancellationToken cancellationToken)
    {
        var availability = TechnicianRules.OneOf(request.Availability, TechnicianAvailability.All, "availability")
                           ?? throw new BusinessException(ErrorKind.Validation, "MSG02", TechnicianRules.Msg02("availability"), "availability");
        var technician = await technicianRepository.GetByUserIdAsync(actor.UserId, cancellationToken)
                         ?? throw BusinessException.NotFound("technician profile");

        // Only future assignments look at availability; tasks already assigned are left as they are.
        technician.SetAvailability(availability, clock.GetUtcNow().UtcDateTime);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        var open = await assignmentRepository.CountOpenByTechnicianAsync([technician.Id], cancellationToken);
        return mapper.Map<TechnicianResponse>(technician) with { OpenTaskCount = open.GetValueOrDefault(technician.Id) };
    }
}
