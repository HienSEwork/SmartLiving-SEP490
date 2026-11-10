namespace SmartLiving.Api.Features.Utilities;

public sealed record ElectricityReadingRequest(Guid RoomId, string PeriodMonth, decimal PreviousIndex, decimal CurrentIndex,
    string? PhotoUrl = null, string? Note = null);

public sealed record TransferElectricityRequest(Guid DestinationOccupancyId, decimal SourcePreviousIndex,
    decimal SourceClosingIndex, decimal DestinationStartingIndex, string? Note = null);
