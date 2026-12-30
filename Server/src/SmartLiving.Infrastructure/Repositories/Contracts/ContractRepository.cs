using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

public sealed class ContractRepository(SmartLivingDbContext context)
    : GenericRepository<RentalContract>(context), IContractRepository
{
    // A renewed contract stays in force until its own end date; its successor starts the day after (UC-105).
    public Task<bool> HasOverlappingActiveAsync(Guid roomId, DateOnly startDate, DateOnly endDate, Guid? excludeId, CancellationToken cancellationToken) =>
        Set.AnyAsync(c => c.RoomId == roomId && (c.Status == ContractStatus.Active || c.Status == ContractStatus.Renewed)
            && c.StartDate <= endDate && startDate <= c.EndDate
            && (!excludeId.HasValue || c.Id != excludeId.Value), cancellationToken);

    public Task<bool> HasActiveForRoomAsync(Guid roomId, CancellationToken cancellationToken) =>
        Set.AnyAsync(c => c.RoomId == roomId && c.Status == ContractStatus.Active, cancellationToken);

    public Task<bool> HasActiveCoveringAsync(Guid roomId, DateOnly day, CancellationToken cancellationToken) =>
        Set.AnyAsync(c => c.RoomId == roomId && (c.Status == ContractStatus.Active || c.Status == ContractStatus.Renewed)
            && c.StartDate <= day && c.EndDate >= day, cancellationToken);

    public Task<RentalContract?> FindCoveringAsync(Guid roomId, DateOnly day, CancellationToken cancellationToken) =>
        Set.AsNoTracking()
            .Where(c => c.RoomId == roomId && (c.Status == ContractStatus.Active || c.Status == ContractStatus.Renewed)
                && c.StartDate <= day && c.EndDate >= day)
            .OrderByDescending(c => c.StartDate)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<bool> HasActiveForMiniHouseAsync(Guid miniHouseId, CancellationToken cancellationToken) =>
        Set.AnyAsync(c => c.Status == ContractStatus.Active
            && Context.Set<Room>().Any(r => r.Id == c.RoomId && r.MiniHouseId == miniHouseId), cancellationToken);

    public async Task<int> MaxSequenceForYearAsync(int year, CancellationToken cancellationToken)
    {
        var prefix = $"HD-{year}-";
        var numbers = await Set.AsNoTracking()
            .Where(c => c.ContractNo.StartsWith(prefix))
            .Select(c => c.ContractNo)
            .ToListAsync(cancellationToken);
        return numbers
            .Select(n => int.TryParse(n[prefix.Length..], out var seq) ? seq : 0)
            .DefaultIfEmpty(0)
            .Max();
    }
}
