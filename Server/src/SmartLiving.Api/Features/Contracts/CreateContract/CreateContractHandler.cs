using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Contracts;

/// <summary>UC-102 Create Rental Contract: a Draft for a room and a resident of the same owner (BR-19, BR-47).</summary>
public sealed class CreateContractHandler(ContractService contracts, IContractRepository repository)
{
    public async Task<ContractResponse> HandleAsync(CreateContractRequest request, Guid ownerId, CancellationToken cancellationToken)
    {
        ContractService.ValidateTerms(request.StartDate, request.EndDate, request.MonthlyRent, request.DepositAmount,
            request.PaymentDueDay, request.Terms);

        var (room, house) = await contracts.GetManagedRoomAsync(request.RoomId, ownerId, cancellationToken);
        house.EnsureActive();
        if (room.Status == RoomStatus.Inactive)
        {
            throw new BusinessException(ErrorKind.Conflict, "ROOM_INACTIVE", "Phòng đã ngưng hoạt động, không thể lập hợp đồng.", "roomId");
        }
        var resident = await contracts.GetManagedResidentAsync(request.ResidentId, ownerId, cancellationToken);
        if (resident.Status != ActiveStatus.Active)
        {
            throw new BusinessException(ErrorKind.Conflict, "RESIDENT_INACTIVE", "Cư dân đã ngưng hoạt động, không thể lập hợp đồng.", "residentId");
        }
        await contracts.EnsureHolderFitsRoomAsync(room, resident.Id, cancellationToken);
        await contracts.EnsureNoOverlapAsync(room.Id, request.StartDate, request.EndDate, null, cancellationToken);

        var contract = new RentalContract(Guid.NewGuid(), await contracts.NextContractNoAsync(cancellationToken), house.Id,
            room.Id, resident.Id, request.StartDate, request.EndDate, request.MonthlyRent, request.DepositAmount,
            request.PaymentDueDay, ownerId, contracts.Now, string.IsNullOrWhiteSpace(request.Terms) ? null : request.Terms.Trim());

        await repository.AddAsync(contract, cancellationToken);
        await contracts.RecordAsync(ContractAuditAction.Created, contract, ownerId, $"Phòng {room.RoomCode}, cư dân {resident.FullName}", cancellationToken);
        await contracts.SaveAsync(cancellationToken);
        return ContractService.ToResponse(contract, room, house, resident);
    }
}
