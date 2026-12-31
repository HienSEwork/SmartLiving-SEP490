using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;

namespace SmartLiving.Api.Features.Residents;

/// <summary>
/// UC-23 Update Resident Information: identity uniqueness is checked again; occupancy and contracts are untouched. A
/// resident without an account gets one when a new sign-in email is entered.
/// </summary>
public sealed class UpdateResidentHandler(ResidentService residents, ResidentAccountService accounts)
{
    public async Task<ResidentResponse> HandleAsync(Guid id, SaveResidentRequest request, Guid ownerId, CancellationToken cancellationToken)
    {
        var resident = await residents.GetManagedAsync(id, ownerId, cancellationToken);
        if (resident.Status != ActiveStatus.Active)
        {
            throw new BusinessException(ErrorKind.Conflict, "RESIDENT_INACTIVE", "Cư dân đã ngưng hoạt động, không thể chỉnh sửa.");
        }
        var input = await residents.ValidateAsync(request, ownerId, id, cancellationToken);
        ResidentService.EnsureNoSecondAccount(resident, input);
        resident.UpdateDetails(input.FullName, input.IdentityNo, input.Phone, input.Email, input.DateOfBirth,
            input.Gender, input.HometownAddress, input.EmergencyContactName, input.EmergencyContactPhone, residents.Now);
        IssuedAccountResponse? issued = null;
        if (input.NewAccountEmail is { } signIn)
        {
            issued = await accounts.CreateForAsync(resident, signIn, ownerId, cancellationToken);
        }
        else
        {
            await residents.RequestAccountLinkAsync(resident, input.AccountId, null, cancellationToken);
        }
        await residents.SaveAsync(cancellationToken);
        if (issued is not null)
        {
            issued = await accounts.NotifyAsync(issued, resident, cancellationToken);
        }
        return await residents.ToResponseAsync(resident, cancellationToken) with { IssuedAccount = issued };
    }
}
