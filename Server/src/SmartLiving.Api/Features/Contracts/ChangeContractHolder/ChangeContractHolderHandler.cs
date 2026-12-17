using System.Globalization;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Contracts;

/// <summary>
/// Ends the contract for its holder and opens one for another person of the room, for the rest of the term and on the
/// same terms (see <see cref="HolderChangeService"/>). The room is never without a contract, nobody has to move out
/// first, the deposit stays with the room and earlier debts stay with the old holder. Both are told.
/// </summary>
public sealed class ChangeContractHolderHandler(
    HolderChangeService holders,
    ContractService contracts,
    IContractRepository repository,
    AuditTrail audit)
{
    private const int MaxReasonLength = 200;
    private static readonly CultureInfo Vietnamese = CultureInfo.GetCultureInfo("vi-VN");

    public async Task<ContractResponse> HandleAsync(Guid id, ChangeContractHolderRequest request, Guid ownerId, CancellationToken cancellationToken)
    {
        var reason = request.Reason?.Trim();
        if (string.IsNullOrEmpty(reason))
        {
            throw new BusinessException(ErrorKind.Validation, "MSG02", "Vui lòng nhập lý do đổi người đứng tên.", "reason");
        }
        if (reason.Length > MaxReasonLength)
        {
            throw ContractService.Invalid("reason", $"Lý do tối đa {MaxReasonLength} ký tự.");
        }

        var plan = await holders.PlanAsync(id, ownerId, cancellationToken);
        var (current, room, house, oldHolder) = plan.Managed;
        if (request.ResidentId == oldHolder.Id)
        {
            throw ContractService.Invalid("residentId", "Người này đang đứng tên hợp đồng. Hãy chọn người khác.");
        }
        var newHolder = await contracts.GetManagedResidentAsync(request.ResidentId, ownerId, cancellationToken);
        if (plan.Candidates.All(c => c.ResidentId != newHolder.Id))
        {
            throw new BusinessException(ErrorKind.Conflict, "HOLDER_NOT_IN_ROOM",
                $"Người đứng tên mới phải là người đang ở phòng {room.RoomCode}.", "residentId");
        }

        var numbers = await contracts.NextContractNosAsync(plan.Takeovers.Count, cancellationToken);
        var successors = new List<RentalContract>();
        for (var i = 0; i < plan.Takeovers.Count; i++)
        {
            var (old, start) = plan.Takeovers[i];
            var isLast = i == plan.Takeovers.Count - 1;
            successors.Add(new RentalContract(Guid.NewGuid(), numbers[i], old.MiniHouseId, old.RoomId, newHolder.Id, start, old.EndDate,
                old.MonthlyRent, old.DepositAmount, old.PaymentDueDay, ownerId, contracts.Now, old.Terms,
                i == 0 ? plan.Ends[0].Id : successors[i - 1].Id, isLast ? ContractStatus.Active : ContractStatus.Renewed));
        }
        var contract = successors[^1];

        var owing = await contracts.OwingAsync(plan.Ends.Select(c => c.Id).ToList(), cancellationToken);
        var detail = $"{oldHolder.FullName} → {newHolder.FullName}, hợp đồng {contract.ContractNo} từ {plan.StartDate:dd/MM/yyyy}. Lý do: {reason}"
            + (owing.Amount > 0 ? $". {oldHolder.FullName} còn nợ {Money(owing.Amount)} theo hợp đồng cũ" : string.Empty)
            + (owing.Repairs > 0 ? $". {oldHolder.FullName} còn {Money(owing.Repairs)} chi phí sửa chữa chưa thu" : string.Empty);
        foreach (var old in plan.Ends)
        {
            old.Terminate($"Đổi người đứng tên: {reason}", contracts.Now);
            await contracts.RecordAsync(ContractAuditAction.HolderChanged, old, ownerId, detail, cancellationToken);
        }

        var place = $"{current.ContractNo} → {contract.ContractNo} · {room.RoomCode} · {house.Name}";
        await audit.AddAsync(ResidentHistory.ContractHandedOver, ResidentHistory.EntityName, oldHolder.Id, place, ownerId, cancellationToken);
        await audit.AddAsync(ResidentHistory.ContractTakenOver, ResidentHistory.EntityName, newHolder.Id, place, ownerId, cancellationToken);
        await contracts.NotifyResidentAsync(oldHolder, current, "Hợp đồng thuê đã đổi người đứng tên", owing.Amount > 0
            ? $"Hợp đồng {current.ContractNo} phòng {room.RoomCode} được chuyển sang {newHolder.FullName} từ ngày {plan.StartDate:dd/MM/yyyy}. Bạn còn {Money(owing.Amount)} chưa thanh toán theo hợp đồng cũ."
            : $"Hợp đồng {current.ContractNo} phòng {room.RoomCode} được chuyển sang {newHolder.FullName} từ ngày {plan.StartDate:dd/MM/yyyy}.", cancellationToken);
        await contracts.NotifyResidentAsync(newHolder, contract, $"Bạn đứng tên hợp đồng phòng {room.RoomCode}",
            $"Bạn đứng tên hợp đồng {contract.ContractNo} phòng {room.RoomCode} từ {plan.StartDate:dd/MM/yyyy} đến {contract.EndDate:dd/MM/yyyy}, "
            + $"tiền thuê {Money(successors[0].MonthlyRent)} mỗi tháng. Khoản nợ trước đó vẫn thuộc người đứng tên cũ.", cancellationToken);

        // The old contracts leave Active before the new one claims the room (one Active contract per room).
        await contracts.SaveInOrderAsync(async () =>
        {
            foreach (var successor in successors)
            {
                await repository.AddAsync(successor, cancellationToken);
                await contracts.RecordAsync(ContractAuditAction.Created, successor, ownerId,
                    $"Nhận chuyển từ hợp đồng {current.ContractNo} ({oldHolder.FullName}), giữ nguyên tiền thuê và tiền cọc {Money(successor.DepositAmount)}", cancellationToken);
            }
        }, cancellationToken);
        return ContractService.ToResponse(contract, room, house, newHolder);
    }

    private static string Money(decimal amount) => $"{amount.ToString("N0", Vietnamese)}đ";
}
