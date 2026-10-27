using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Api.Features.Contracts;

/// <summary>
/// UC-106 Terminate Contract: a Draft or Active contract ends with a reason. Blocked while the resident still lives in
/// the room (check-out first). The history and earlier bills stay available.
/// </summary>
public sealed class TerminateContractHandler(ContractService contracts, SmartLivingDbContext context)
{
    public async Task<ContractResponse> HandleAsync(Guid id, TerminateContractRequest request, Guid ownerId, CancellationToken cancellationToken)
    {
        var reason = request.Reason?.Trim();
        if (string.IsNullOrEmpty(reason))
        {
            throw new BusinessException(ErrorKind.Validation, "MSG02", "Vui lòng nhập lý do chấm dứt hợp đồng.", "reason");
        }
        if (reason.Length > ContractService.MaxReasonLength)
        {
            throw ContractService.Invalid("reason", $"Lý do tối đa {ContractService.MaxReasonLength} ký tự.");
        }

        var managed = await contracts.GetManagedAsync(id, ownerId, cancellationToken);
        var contract = managed.Contract;
        if (contract.Status is not (ContractStatus.Draft or ContractStatus.Active))
        {
            throw new BusinessException(ErrorKind.Conflict, "CONTRACT_NOT_TERMINABLE", "Hợp đồng này đã kết thúc trước đó.");
        }
        var stillLiving = await context.Set<Occupancy>().AnyAsync(o => o.RoomId == contract.RoomId
            && o.ResidentId == contract.ResidentId && o.Status == OccupancyStatus.Active, cancellationToken);
        if (stillLiving)
        {
            throw new BusinessException(ErrorKind.Conflict, "OCCUPANCY_STILL_ACTIVE",
                "Cư dân vẫn đang ở phòng. Vui lòng làm thủ tục trả phòng trước khi chấm dứt hợp đồng.");
        }

        contract.Terminate(reason, contracts.Now);
        await contracts.RecordAsync(ContractAuditAction.Terminated, contract, ownerId, reason, cancellationToken);
        await contracts.NotifyResidentAsync(managed.Resident, contract, "Hợp đồng thuê đã chấm dứt",
            $"Hợp đồng {contract.ContractNo} phòng {managed.Room.RoomCode} đã chấm dứt. Lý do: {reason}", cancellationToken);
        await contracts.SaveAsync(cancellationToken);
        return ContractService.ToResponse(managed);
    }
}
