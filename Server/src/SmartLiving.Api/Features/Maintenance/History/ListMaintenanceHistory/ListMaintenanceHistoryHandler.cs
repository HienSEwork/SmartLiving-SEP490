using AutoMapper;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Maintenance;

/// <summary>UC-60 filter. <see cref="From"/> and <see cref="To"/> are inclusive creation dates in Vietnam time.</summary>
public sealed record MaintenanceHistoryQuery(
    Guid? MiniHouseId, Guid? RoomId, Guid? TechnicianId, string? Status, DateOnly? From, DateOnly? To);

public sealed class ListMaintenanceHistoryHandler(IMaintenanceRequestRepository requestRepository, IMapper mapper)
{
    /// <summary>Open and closed records of the owner's Mini-Houses, filterable by Mini-House, room, technician, status and creation date.</summary>
    public async Task<IReadOnlyList<MaintenanceHistoryItemResponse>> HandleAsync(Actor actor,
        MaintenanceHistoryQuery query, CancellationToken cancellationToken)
    {
        var status = MaintenanceRules.OneOf(query.Status, MaintenanceRequestStatus.All, "status");
        if (query.From is { } from && query.To is { } to && from > to)
        {
            throw MaintenanceRules.Invalid("to");
        }
        var filter = new MaintenanceRequestFilter
        {
            OwnerId = actor.Role == AppRoles.Admin ? null : actor.UserId,
            MiniHouseId = query.MiniHouseId,
            RoomId = query.RoomId,
            TechnicianId = query.TechnicianId,
            Statuses = status is null ? null : [status],
            CreatedFrom = query.From is { } first ? VietnamTime.StartOfDayUtc(first) : null,
            CreatedBefore = query.To is { } last ? VietnamTime.StartOfDayUtc(last.AddDays(1)) : null,
        };
        return mapper.Map<List<MaintenanceHistoryItemResponse>>(await requestRepository.SearchAsync(filter, cancellationToken));
    }
}
