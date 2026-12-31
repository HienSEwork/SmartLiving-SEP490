using SmartLiving.Api.Common;
using SmartLiving.Domain.Exceptions;

namespace SmartLiving.Api.Features.Maintenance;

public sealed class ListTechnicianBusySlotsHandler(TechnicianScheduleService schedule)
{
    /// <exception cref="BusinessException">NOT_FOUND outside the owner's roster, MSG03 for an invalid range.</exception>
    public Task<IReadOnlyList<TechnicianBusySlotResponse>> HandleAsync(Actor actor, Guid technicianId, DateTimeOffset? from,
        DateTimeOffset? to, CancellationToken cancellationToken) =>
        schedule.ListBusyAsync(actor, technicianId, from, to, cancellationToken);
}
