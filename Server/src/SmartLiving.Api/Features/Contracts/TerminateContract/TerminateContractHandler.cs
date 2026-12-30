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
    private static readonly System.Globalization.CultureInfo Vietnamese = System.Globalization.CultureInfo.GetCultureInfo("vi-VN");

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

        var refunded = request.DepositRefunded;
        var deducted = request.DepositDeducted;
        var note = request.SettlementNote?.Trim();
        if (refunded < 0) throw ContractService.Invalid("depositRefunded", "Tiền cọc hoàn lại không được âm.");
        if (deducted < 0) throw ContractService.Invalid("depositDeducted", "Tiền cọc khấu trừ không được âm.");
        if (note?.Length > ContractService.MaxReasonLength)
        {
            throw ContractService.Invalid("settlementNote", $"Ghi chú quyết toán tối đa {ContractService.MaxReasonLength} ký tự.");
        }

        var managed = await contracts.GetManagedAsync(id, ownerId, cancellationToken);
        var contract = managed.Contract;
        if ((refunded ?? 0) + (deducted ?? 0) > contract.DepositAmount)
        {
            throw ContractService.Invalid("depositRefunded",
                $"Tổng tiền hoàn và khấu trừ không được vượt tiền cọc {contract.DepositAmount.ToString("N0", Vietnamese)}đ.");
        }
        // The deposit of a draft was only agreed: it is received when the contract is activated (UC-104).
        if (contract.Status == ContractStatus.Draft && (refunded > 0 || deducted > 0))
        {
            throw ContractService.Invalid("depositRefunded", "Hợp đồng nháp chưa nhận cọc nên không có tiền cọc để quyết toán.");
        }
        if (deducted > 0 && string.IsNullOrEmpty(note))
        {
            throw new BusinessException(ErrorKind.Validation, "MSG02", "Vui lòng ghi lý do khấu trừ tiền cọc.", "settlementNote");
        }
        // An Expired contract is ended the same way once the resident has left (deposit settled, history kept).
        if (contract.Status is not (ContractStatus.Draft or ContractStatus.Active or ContractStatus.Expired))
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

        // What is still owed under the contract stays on its dues; it is shown here so the settlement can take it into account.
        var owing = await contracts.OwingAsync([contract.Id], cancellationToken);
        var detail = reason;
        if (refunded is not null || deducted is not null)
        {
            detail += $". Quyết toán cọc: hoàn {(refunded ?? 0).ToString("N0", Vietnamese)}đ, khấu trừ {(deducted ?? 0).ToString("N0", Vietnamese)}đ"
                      + (string.IsNullOrEmpty(note) ? string.Empty : $" ({note})");
        }
        if (owing.Amount > 0)
        {
            detail += $". Còn nợ {owing.Amount.ToString("N0", Vietnamese)}đ chưa thanh toán";
        }
        if (owing.Repairs > 0)
        {
            detail += $". Còn {owing.Repairs.ToString("N0", Vietnamese)}đ chi phí sửa chữa chưa thu";
        }
        if (detail.Length > 700) detail = detail[..700];

        contract.Terminate(reason, contracts.Now);
        await contracts.RecordAsync(ContractAuditAction.Terminated, contract, ownerId, detail, cancellationToken);
        // Ending a renewal also ends what it renewed while that is still in force (renewed early, possibly more than once).
        var previousId = contract.RenewedFromId;
        while (previousId is { } renewedId
            && await context.Set<RentalContract>().FirstOrDefaultAsync(c => c.Id == renewedId, cancellationToken) is { } previous
            && previous.Status == ContractStatus.Renewed && previous.EndDate >= contracts.Today)
        {
            previousId = previous.RenewedFromId;
            previous.Terminate(reason, contracts.Now);
            await contracts.RecordAsync(ContractAuditAction.Terminated, previous, ownerId,
                $"Chấm dứt cùng hợp đồng gia hạn {contract.ContractNo}. {reason}", cancellationToken);
        }
        await contracts.NotifyResidentAsync(managed.Resident, contract, "Hợp đồng thuê đã chấm dứt",
            $"Hợp đồng {contract.ContractNo} phòng {managed.Room.RoomCode} đã chấm dứt. Lý do: {detail}.", cancellationToken);
        await contracts.SaveAsync(cancellationToken);
        return ContractService.ToResponse(managed);
    }
}
