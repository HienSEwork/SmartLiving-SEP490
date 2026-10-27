using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Residents;

/// <summary>UC-21 Add Resident: stored in the owner's scope (BR-16) without a room yet.</summary>
public sealed class CreateResidentHandler(ResidentService residents, IResidentRepository repository)
{
    public async Task<ResidentResponse> HandleAsync(SaveResidentRequest request, Guid ownerId, CancellationToken cancellationToken)
    {
        var input = await residents.ValidateAsync(request, ownerId, null, cancellationToken);
        var resident = new Resident(Guid.NewGuid(), ownerId, input.UserId, input.FullName, input.IdentityNo, input.Phone,
            input.Email, input.DateOfBirth, residents.Now, input.Gender, input.HometownAddress, input.EmergencyContactName,
            input.EmergencyContactPhone);
        await repository.AddAsync(resident, cancellationToken);
        await residents.SaveAsync(cancellationToken);
        return await residents.ToResponseAsync(resident, cancellationToken);
    }
}
