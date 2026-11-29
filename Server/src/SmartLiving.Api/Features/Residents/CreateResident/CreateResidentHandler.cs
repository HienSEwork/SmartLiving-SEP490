using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Residents;

/// <summary>
/// UC-21 Add Resident: stored in the owner's scope (BR-16) and assigned to a room in the same step, waiting for
/// check-in. The resident gets a sign-in at once: a new email has an account created for it, an email that already has a
/// Resident account is asked to accept the link. A former tenant with the same identity number is reactivated instead of
/// duplicated.
/// </summary>
public sealed class CreateResidentHandler(
    ResidentService residents,
    ResidentAccountService accounts,
    IResidentRepository repository,
    IOccupancyRepository occupancies)
{
    public async Task<ResidentResponse> HandleAsync(CreateResidentRequest request, Guid ownerId, CancellationToken cancellationToken)
    {
        var room = await residents.GetRoomForNewResidentAsync(request.RoomId, ownerId, cancellationToken);
        if (request.CheckInDate is not { } checkInDate) throw ResidentService.Required("checkInDate", "ngày vào ở");

        var returning = await residents.FindInactiveAsync(ownerId, request.IdentityNo, cancellationToken);
        var input = await residents.ValidateAsync(request.Details, ownerId, returning?.Id, cancellationToken);
        if (input.AccountId is null && input.NewAccountEmail is null)
        {
            throw ResidentService.Required("accountEmail", "email đăng nhập của cư dân");
        }
        ResidentService.EnsureNoSecondAccount(returning, input);
        var isRepresentative = await residents.ResolveRepresentativeAsync(room, request.IsRepresentative, cancellationToken);

        var now = residents.Now;
        var resident = returning;
        if (resident is null)
        {
            resident = new Resident(Guid.NewGuid(), ownerId, null, input.FullName, input.IdentityNo, input.Phone,
                input.Email, input.DateOfBirth, now, input.Gender, input.HometownAddress, input.EmergencyContactName,
                input.EmergencyContactPhone);
            await repository.AddAsync(resident, cancellationToken);
        }
        else
        {
            resident.UpdateDetails(input.FullName, input.IdentityNo, input.Phone, input.Email, input.DateOfBirth,
                input.Gender, input.HometownAddress, input.EmergencyContactName, input.EmergencyContactPhone, now);
            resident.Reactivate(now);
        }
        IssuedAccountResponse? issued = null;
        if (input.NewAccountEmail is { } signIn)
        {
            issued = await accounts.CreateForAsync(resident, signIn, ownerId, cancellationToken);
        }
        else
        {
            await residents.RequestAccountLinkAsync(resident, input.AccountId, room, cancellationToken);
        }

        await occupancies.AddAsync(new Occupancy(Guid.NewGuid(), room.Id, resident.Id, checkInDate, isRepresentative,
            null, null, OccupancyStatus.Assigned, now), cancellationToken);
        await residents.SaveAsync(cancellationToken);
        if (issued is not null)
        {
            issued = await accounts.NotifyAsync(issued, resident, cancellationToken);
        }
        return await residents.ToResponseAsync(resident, cancellationToken) with { IssuedAccount = issued };
    }
}
