namespace SmartLiving.Api.Features.Occupancies;

/// <summary>
/// <c>NextRepresentativeOccupancyId</c>: the roommate who takes over when the representative leaves; omitted, the one who
/// has lived there longest does. Ignored when the person leaving is not the representative.
/// </summary>
public sealed record CheckOutOccupancyRequest(
    DateOnly? CheckOutDate = null,
    string? Note = null,
    Guid? NextRepresentativeOccupancyId = null);
