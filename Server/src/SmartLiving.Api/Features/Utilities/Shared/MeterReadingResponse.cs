using SmartLiving.Domain.Entities;

namespace SmartLiving.Api.Features.Utilities;

/// <summary>FE-07/FE-08 read model returned to clients.</summary>
public sealed record MeterReadingResponse(Guid Id, Guid RoomId, string UtilityType, string PeriodMonth, string ReadingKind, decimal PreviousIndex, decimal CurrentIndex, decimal Consumption, bool IsBilled, DateTime RecordedAt, string? PhotoUrl = null, string? Note = null);
