using System.Globalization;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Contracts;

/// <summary>
/// UC-104 Record Deposit and Activate Contract: a Draft becomes Active once the deposit is received and no other Active
/// contract overlaps it (BR-47). The receipt is kept in the contract history; check-in is then allowed (BR-20).
/// </summary>
public sealed class ActivateContractHandler(ContractService contracts, IContractRepository repository)
{
    private static readonly CultureInfo Vietnamese = CultureInfo.GetCultureInfo("vi-VN");

    private static readonly Dictionary<string, string> PaymentMethods = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Cash"] = "tiền mặt",
        ["BankTransfer"] = "chuyển khoản",
    };

    public async Task<ContractResponse> HandleAsync(Guid id, ActivateContractRequest request, Guid ownerId, CancellationToken cancellationToken)
    {
        var managed = await contracts.GetManagedAsync(id, ownerId, cancellationToken);
        var contract = managed.Contract;
        if (contract.Status != ContractStatus.Draft)
        {
            throw new BusinessException(ErrorKind.Conflict, "CONTRACT_NOT_DRAFT", "Chỉ hợp đồng nháp mới có thể kích hoạt.");
        }
        if (request.DepositAmount < 0)
        {
            throw ContractService.Invalid("depositAmount", "Tiền cọc không được âm.");
        }
        if (request.DepositReceivedOn > contracts.Today)
        {
            throw ContractService.Invalid("depositReceivedOn", "Ngày nhận cọc không được sau hôm nay.");
        }
        if (string.IsNullOrWhiteSpace(request.PaymentMethod) || !PaymentMethods.TryGetValue(request.PaymentMethod.Trim(), out var method))
        {
            throw ContractService.Invalid("paymentMethod", "Hình thức nhận cọc phải là tiền mặt hoặc chuyển khoản.");
        }
        var note = request.Note?.Trim();
        if (note?.Length > ContractService.MaxReasonLength)
        {
            throw ContractService.Invalid("note", $"Ghi chú tối đa {ContractService.MaxReasonLength} ký tự.");
        }
        if (contract.EndDate < contracts.Today)
        {
            throw new BusinessException(ErrorKind.Conflict, "CONTRACT_PERIOD_PASSED", "Thời hạn hợp đồng đã kết thúc, không thể kích hoạt.");
        }
        // A room holds one Active contract at a time (BR-47, UX_Contracts_ActiveRoom); a later draft waits until it ends.
        if (await repository.HasActiveForRoomAsync(contract.RoomId, cancellationToken))
        {
            throw new BusinessException(ErrorKind.Conflict, "CONTRACT_OVERLAP",
                "Phòng đang có hợp đồng hiệu lực khác. Hãy chấm dứt hoặc gia hạn hợp đồng đó trước.");
        }

        // The draft may be old: the house or the room can be closed, its holder can have left, or other people can live in the room by now.
        ContractService.EnsureRentable(managed.Room, managed.House);
        ContractService.EnsureHolderStillRents(managed.Resident);
        await contracts.EnsureHolderFitsRoomAsync(managed.Room, managed.Resident.Id, cancellationToken);
        await contracts.EnsureNoOverlapAsync(contract.RoomId, contract.StartDate, contract.EndDate, contract.Id, cancellationToken);

        contract.Activate(request.DepositAmount, contracts.Now);
        var detail = $"Nhận cọc {request.DepositAmount.ToString("N0", Vietnamese)}đ ngày {request.DepositReceivedOn:dd/MM/yyyy} bằng {method}"
            + (string.IsNullOrEmpty(note) ? "." : $". {note}");
        await contracts.RecordAsync(ContractAuditAction.Activated, contract, ownerId, detail, cancellationToken);
        await contracts.NotifyResidentAsync(managed.Resident, contract, "Hợp đồng thuê đã có hiệu lực",
            $"Hợp đồng {contract.ContractNo} phòng {managed.Room.RoomCode} có hiệu lực từ {contract.StartDate:dd/MM/yyyy} đến {contract.EndDate:dd/MM/yyyy}.",
            cancellationToken);
        await contracts.SaveAsync(cancellationToken);
        return ContractService.ToResponse(managed);
    }
}
