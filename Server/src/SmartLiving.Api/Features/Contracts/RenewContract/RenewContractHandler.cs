using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Contracts;

/// <summary>
/// UC-105 Renew Contract: the Active contract is marked Renewed and an Active successor starts the day after it ends,
/// with the previous terms unless edited. The renewed contract stays in force until its own end date, so renewing early
/// never leaves the room without a contract. The resident is notified.
/// </summary>
public sealed class RenewContractHandler(ContractService contracts, IContractRepository repository)
{
    public async Task<ContractResponse> HandleAsync(Guid id, RenewContractRequest request, Guid ownerId, CancellationToken cancellationToken)
    {
        var managed = await contracts.GetManagedAsync(id, ownerId, cancellationToken);
        var current = managed.Contract;
        // A contract that just expired while the resident stayed on can still be renewed from the day after it ended.
        if (current.Status is not (ContractStatus.Active or ContractStatus.Expired))
        {
            throw new BusinessException(ErrorKind.Conflict, "CONTRACT_NOT_ACTIVE", "Chỉ hợp đồng đang hiệu lực hoặc vừa hết hạn mới có thể gia hạn.");
        }

        if (current.StartDate > contracts.Today)
        {
            throw new BusinessException(ErrorKind.Conflict, "CONTRACT_NOT_STARTED",
                $"Hợp đồng {current.ContractNo} bắt đầu từ ngày {current.StartDate:dd/MM/yyyy}, chưa thể gia hạn tiếp.");
        }

        var start = current.EndDate.AddDays(1);
        var rent = request.MonthlyRent ?? current.MonthlyRent;
        var deposit = request.DepositAmount ?? current.DepositAmount;
        var dueDay = request.PaymentDueDay ?? current.PaymentDueDay;
        var terms = string.IsNullOrWhiteSpace(request.Terms) ? current.Terms : request.Terms.Trim();
        if (request.NewEndDate <= current.EndDate)
        {
            throw ContractService.Invalid("newEndDate", "Ngày kết thúc mới phải sau ngày kết thúc hiện tại.");
        }
        if (request.NewEndDate <= contracts.Today)
        {
            throw ContractService.Invalid("newEndDate", "Ngày kết thúc mới phải sau hôm nay.");
        }
        ContractService.ValidateTerms(start, request.NewEndDate, rent, deposit, dueDay, terms);
        ContractService.EnsureRentable(managed.Room, managed.House);
        ContractService.EnsureHolderStillRents(managed.Resident);
        // They can still rent from this owner, in another room.
        if ((await contracts.HolderLeftAsync([current.Id], cancellationToken)).Contains(current.Id))
        {
            throw new BusinessException(ErrorKind.Conflict, "CONTRACT_HOLDER_LEFT",
                $"{managed.Resident.FullName} không còn ở phòng {managed.Room.RoomCode} nên không thể gia hạn. Hãy đổi người đứng tên hoặc chấm dứt hợp đồng.");
        }
        await contracts.EnsureHolderFitsRoomAsync(managed.Room, managed.Resident.Id, cancellationToken);
        await contracts.EnsureNoOverlapAsync(current.RoomId, start, request.NewEndDate, current.Id, cancellationToken);

        var successor = new RentalContract(Guid.NewGuid(), await contracts.NextContractNoAsync(cancellationToken),
            current.MiniHouseId, current.RoomId, current.ResidentId, start, request.NewEndDate, rent, deposit, dueDay,
            ownerId, contracts.Now, terms, current.Id, ContractStatus.Active);

        current.MarkRenewed(contracts.Now);
        await contracts.RecordAsync(ContractAuditAction.Renewed, current, ownerId, $"Gia hạn bằng hợp đồng {successor.ContractNo}", cancellationToken);

        // The current contract leaves Active before its successor claims the room (one Active contract per room).
        await contracts.SaveInOrderAsync(async () =>
        {
            await repository.AddAsync(successor, cancellationToken);
            await contracts.RecordAsync(ContractAuditAction.Created, successor, ownerId, $"Gia hạn từ hợp đồng {current.ContractNo}", cancellationToken);
            await contracts.NotifyResidentAsync(managed.Resident, successor, "Hợp đồng thuê đã được gia hạn",
                $"Hợp đồng phòng {managed.Room.RoomCode} được gia hạn đến {request.NewEndDate:dd/MM/yyyy} (số {successor.ContractNo}).",
                cancellationToken);
        }, cancellationToken);

        return ContractService.ToResponse(successor, managed.Room, managed.House, managed.Resident);
    }
}
