using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;

namespace SmartLiving.Api.Features.Residents;

/// <summary>
/// UC-23: a new temporary password (and a corrected sign-in email) for a resident who has not signed in yet. Shown to
/// the owner once, as when the account was created.
/// </summary>
public sealed class ReissueAccountHandler(ResidentService residents, ResidentAccountService accounts)
{
    public async Task<ResidentResponse> HandleAsync(Guid id, ReissueAccountRequest request, Guid ownerId, CancellationToken cancellationToken)
    {
        var resident = await residents.GetManagedAsync(id, ownerId, cancellationToken);
        if (resident.Status != ActiveStatus.Active)
        {
            throw new BusinessException(ErrorKind.Conflict, "RESIDENT_INACTIVE", "Cư dân đã ngưng hoạt động, không thể chỉnh sửa.");
        }
        var issued = await accounts.ReissueAsync(resident, ResidentService.ParseSignInEmail(request.Email, "email"), ownerId, cancellationToken);
        await residents.SaveAsync(cancellationToken);
        await accounts.EndSessionsAsync(resident);
        issued = await accounts.NotifyAsync(issued, resident, cancellationToken);
        return await residents.ToResponseAsync(resident, cancellationToken) with { IssuedAccount = issued };
    }
}
