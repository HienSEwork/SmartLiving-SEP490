using SmartLiving.Api.Common;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Technicians;

public sealed class UpdateTechnicianHandler(
    ITechnicianRepository technicianRepository, TechnicianRosterService roster, IUnitOfWork unitOfWork, TimeProvider clock)
{
    public async Task<TechnicianDetailResponse> HandleAsync(Actor actor, Guid id, UpdateTechnicianRequest request, CancellationToken cancellationToken)
    {
        var technician = await roster.GetOwnedAsync(actor, id, cancellationToken);
        var (fullName, phone, specialty) = TechnicianRules.ValidateInfo(request.FullName, request.Phone, request.Specialty);
        if (await technicianRepository.PhoneExistsAsync(actor.UserId, phone, technician.Id, cancellationToken))
        {
            throw TechnicianRules.DuplicatePhone();
        }

        technician.UpdateInfo(fullName, phone, specialty, clock.GetUtcNow().UtcDateTime);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await roster.GetDetailAsync(actor, id, cancellationToken);
    }
}
