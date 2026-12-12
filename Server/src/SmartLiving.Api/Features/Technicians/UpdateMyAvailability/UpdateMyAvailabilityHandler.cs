using SmartLiving.Api.Common;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Technicians;

public sealed class UpdateMyAvailabilityHandler(
    ITechnicianRepository technicianRepository, MyTechnicianProfileService profiles, IUnitOfWork unitOfWork, TimeProvider clock)
{
    /// <exception cref="BusinessException">MSG02/MSG03 invalid value, NOT_FOUND when the account is in no roster yet.</exception>
    public async Task<MyTechnicianProfileResponse> HandleAsync(Actor actor, UpdateAvailabilityRequest request, CancellationToken cancellationToken)
    {
        var availability = TechnicianRules.OneOf(request.Availability, TechnicianAvailability.All, "availability")
                           ?? throw new BusinessException(ErrorKind.Validation, "MSG02", TechnicianRules.Msg02("availability"), "availability");
        var entries = await technicianRepository.ListByUserIdAsync(actor.UserId, cancellationToken);
        if (entries.Count == 0)
        {
            throw BusinessException.NotFound("technician profile");
        }

        // One availability for the technician: every owner they work for sees the same value. Only future assignments look at
        // it; tasks already assigned are left as they are.
        var now = clock.GetUtcNow().UtcDateTime;
        foreach (var entry in entries)
        {
            entry.SetAvailability(availability, now);
        }
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await profiles.ReadAsync(actor, cancellationToken);
    }
}
