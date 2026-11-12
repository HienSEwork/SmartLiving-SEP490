using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

public sealed record AnomalyCandidate(
    Guid ReadingId, Guid RoomId, string RoomCode, Guid OwnerId, string MiniHouseName, string UtilityType, string PeriodMonth, decimal Consumption);

public sealed record AnomalyAlertRow(
    Guid Id, Guid RoomId, string RoomCode, string MiniHouseName, string UtilityType, string PeriodMonth,
    decimal BaselineValue, decimal CurrentValue, decimal DeviationPercent, string Severity, string Status, DateTime CreatedAt);

public sealed record OccupiedRoom(Guid RoomId, string FromPeriod);

public interface IAiAnomalyAlertRepository : IGenericRepository<AiAnomalyAlert>
{
    Task<IReadOnlyList<AnomalyCandidate>> ListCandidatesAsync(DateTime since, CancellationToken cancellationToken);

    Task<IReadOnlyList<decimal>> ListHistoryAsync(Guid roomId, string utilityType, string beforePeriod, int take, CancellationToken cancellationToken);

    Task<IReadOnlyList<Guid>> ListResidentUserIdsAsync(Guid roomId, DateOnly movedInBefore, CancellationToken cancellationToken);

    Task<IReadOnlyList<OccupiedRoom>> ListOccupiedRoomsAsync(Guid userId, CancellationToken cancellationToken);

    Task<IReadOnlyList<AnomalyAlertRow>> ListRowsAsync(Guid? ownerId, IReadOnlyCollection<Guid>? roomIds, CancellationToken cancellationToken);
}
