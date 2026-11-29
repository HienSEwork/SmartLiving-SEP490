using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;

namespace SmartLiving.Api.Features.Residents;

/// <summary>UC-23 Update Resident Information: identity uniqueness is checked again; occupancy and contracts are untouched.</summary>
public sealed class UpdateResidentHandler(ResidentService residents)
{
    public async Task<ResidentResponse> HandleAsync(Guid id, SaveResidentRequest request, Guid ownerId, CancellationToken cancellationToken)
    {
        var resident = await residents.GetManagedAsync(id, ownerId, cancellationToken);
        if (resident.Status != ActiveStatus.Active)
        {
            throw new BusinessException(ErrorKind.Conflict, "RESIDENT_INACTIVE", "Cư dân đã ngưng hoạt động, không thể chỉnh sửa.");
        }
        var input = await residents.ValidateAsync(request, ownerId, id, cancellationToken);
        resident.UpdateDetails(input.FullName, input.IdentityNo, input.Phone, input.Email, input.DateOfBirth,
            input.Gender, input.HometownAddress, input.EmergencyContactName, input.EmergencyContactPhone, residents.Now);
        await residents.RequestAccountLinkAsync(resident, input.AccountId, null, cancellationToken);
        await residents.SaveAsync(cancellationToken);
        return await residents.ToResponseAsync(resident, cancellationToken);
    }
}
