using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Occupancies;

/// <summary>UC-28, UC-30: shown before someone leaves: who takes over the room, the contract they hold and what they owe.</summary>
public sealed class CheckDepartureHandler(SmartLivingDbContext context, OccupancyAccessService access,
    IMaintenanceChargeRepository repairCharges)
{
    public async Task<DepartureResponse> HandleAsync(Guid id, Guid actorId, bool isAdmin, CancellationToken cancellationToken)
    {
        var leaving = await access.GetManagedOccupancyAsync(id, actorId, isAdmin, cancellationToken);
        if (leaving.Status is not (OccupancyStatus.Active or OccupancyStatus.Assigned))
        {
            throw new BusinessException(ErrorKind.Conflict, "OCCUPANCY_ALREADY_FINISHED", "Lượt lưu trú này đã kết thúc trước đó.");
        }

        // Same order as IOccupancyRepository.FindNextRepresentativeAsync, so the first one is the automatic choice.
        var staying = await (
                from stay in context.Set<Occupancy>().AsNoTracking()
                join resident in context.Set<Resident>().AsNoTracking() on stay.ResidentId equals resident.Id
                where stay.RoomId == leaving.RoomId && stay.Id != leaving.Id
                      && (stay.Status == OccupancyStatus.Assigned || stay.Status == OccupancyStatus.Active)
                orderby stay.Status == OccupancyStatus.Active ? 0 : 1, stay.CheckInDate, stay.CreatedAt
                select new DepartureRoommateResponse(stay.Id, resident.FullName, stay.CheckInDate, stay.Status))
            .ToListAsync(cancellationToken);
        var living = staying.FindAll(s => s.Status == OccupancyStatus.Active);

        var contracts = await context.Set<RentalContract>().AsNoTracking()
            .Where(c => c.RoomId == leaving.RoomId && c.ResidentId == leaving.ResidentId)
            .Select(c => new { c.Id, c.ContractNo, c.EndDate, c.Status })
            .ToListAsync(cancellationToken);
        var held = contracts.Find(c => c.Status == ContractStatus.Active) ?? contracts.Find(c => c.Status == ContractStatus.Draft);
        var contractIds = contracts.Select(c => c.Id).ToList();
        // Summed in memory: SQLite (tests) cannot SUM decimals.
        var owing = await context.Set<MonthlyDue>().AsNoTracking()
            .Where(d => contractIds.Contains(d.ContractId) && (d.Status == MonthlyDueStatus.Unpaid
                || d.Status == MonthlyDueStatus.PartiallyPaid || d.Status == MonthlyDueStatus.Overdue))
            .Select(d => d.TotalAmount - d.PaidAmount)
            .ToListAsync(cancellationToken);

        var repairs = await repairCharges.PendingOfResidentAsync(leaving.RoomId, leaving.ResidentId, cancellationToken);

        return new DepartureResponse(leaving.IsRepresentative, living.Count > 0 ? living : staying, staying.Count,
            held is null ? null : new HeldContractResponse(held.Id, held.ContractNo, held.EndDate, held.Status), owing.Count, owing.Sum(), repairs);
    }
}
