namespace SmartLiving.Api.Features.Utilities;

public sealed record WaterReadingRequest(Guid RoomId, string PeriodMonth, decimal PreviousIndex, decimal CurrentIndex,
    string? PhotoUrl = null, string? Note = null, bool MeterReplaced = false)
{
    public ElectricityReadingRequest ToReading() => new(RoomId, PeriodMonth, PreviousIndex, CurrentIndex, PhotoUrl, Note, MeterReplaced);
}

public sealed record TransferWaterRequest(Guid DestinationOccupancyId, decimal SourcePreviousIndex,
    decimal SourceClosingIndex, decimal DestinationStartingIndex, string? Note = null)
{
    public TransferElectricityRequest ToTransfer() =>
        new(DestinationOccupancyId, SourcePreviousIndex, SourceClosingIndex, DestinationStartingIndex, Note);
}
