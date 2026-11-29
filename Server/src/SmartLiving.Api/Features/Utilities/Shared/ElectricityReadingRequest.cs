namespace SmartLiving.Api.Features.Utilities;

/// <summary>
/// A periodic reading. <see cref="MeterReplaced"/> marks a new meter fitted in this period: its first index starts the
/// chain again (instead of matching the previous reading) and the note must give the old meter's final index.
/// </summary>
public sealed record ElectricityReadingRequest(Guid RoomId, string PeriodMonth, decimal PreviousIndex, decimal CurrentIndex,
    string? PhotoUrl = null, string? Note = null, bool MeterReplaced = false);

public sealed record TransferElectricityRequest(Guid DestinationOccupancyId, decimal SourcePreviousIndex,
    decimal SourceClosingIndex, decimal DestinationStartingIndex, string? Note = null);
