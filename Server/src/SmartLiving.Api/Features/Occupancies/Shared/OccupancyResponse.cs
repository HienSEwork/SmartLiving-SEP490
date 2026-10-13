namespace SmartLiving.Api.Features.Occupancies;

/// <summary>FE-06 read model returned to clients.</summary>
public sealed record OccupancyResponse(Guid Id, Guid RoomId, Guid ResidentId, DateOnly CheckInDate, DateOnly? CheckOutDate, bool IsRepresentative, string Status);
