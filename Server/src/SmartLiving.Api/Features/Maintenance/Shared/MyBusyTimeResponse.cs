using SmartLiving.Domain.Entities;

namespace SmartLiving.Api.Features.Maintenance;

/// <summary>A busy time as its technician sees it; owners only get <see cref="TechnicianBusySlotResponse"/>, without the note.</summary>
public sealed record MyBusyTimeResponse(Guid Id, DateTime Start, DateTime End, string? Note)
{
    public static MyBusyTimeResponse Of(TechnicianBusyTime entity) => new(entity.Id, entity.StartAt, entity.EndAt, entity.Note);
}
