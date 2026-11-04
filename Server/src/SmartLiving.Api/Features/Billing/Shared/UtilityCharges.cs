using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Billing;

/// <summary>Whether a room's utility bill of a period can be generated (UC-41 / UC-43).</summary>
public static class ChargeStatus
{
    public const string Ready = "Ready";
    public const string Billed = "Billed";
    public const string NoReadings = "NoReadings";
    public const string MissingReading = "MissingReading";
    public const string MissingRate = "MissingRate";
    public const string NoResident = "NoResident";
}

/// <summary>One charged meter reading: consumption × the rate of its Mini-House for the period.</summary>
public sealed record ChargeLine(MeterReading Reading, string RoomCode, UtilityTariff Tariff, bool FromTransfer)
{
    public decimal Amount => decimal.Round(Reading.Consumption * Tariff.UnitPrice, 2);
}

/// <summary>
/// The utility charges of a room for a period. <see cref="Locked"/> are the readings the bill locks (BR-27): the
/// charged ones plus the move-in base readings, which only start the next consumption.
/// </summary>
public sealed record ChargePlan(BillingRoomRow Room, string Status, string? Reason, IReadOnlyList<ChargeLine> Lines,
    IReadOnlyList<MeterReading> Locked)
{
    public decimal Total => Lines.Sum(l => l.Amount);
}

/// <summary>
/// UC-41 Calculate Utility Charges and UC-42 after a room transfer: consumption (BR-26) of the period × the rate of the
/// period (BR-28). The calculation fails when a reading or a rate is missing. When a resident moved in from another
/// room during the period, the move-out readings of the previous room are charged on this room's bill, so the
/// responsible resident gets one bill with both occupancy segments.
/// </summary>
public static class UtilityCharges
{
    public static ChargePlan Plan(BillingRoomRow room, string period, ILookup<Guid, MeterReading> readings,
        ILookup<Guid, UtilityTariff> tariffs)
    {
        if (room.InvoiceId is not null)
        {
            return new ChargePlan(room, ChargeStatus.Billed, $"Đã có hóa đơn {room.InvoiceNo} cho kỳ {BillingRules.PeriodLabel(period)}.", [], []);
        }

        var own = readings[room.RoomId].Where(m => m.PeriodMonth == period && !m.IsBilled).ToList();
        // Move-out readings of a resident who transferred to another room belong to the new room's bill.
        var ownCharged = own.Where(m => m.ReadingKind == ReadingKind.Periodic
                                        || (m.ReadingKind == ReadingKind.Closing && !room.TransferredOut)).ToList();
        var incoming = room.TransfersIn
            .SelectMany(t => readings[t.RoomId]
                .Where(m => m.PeriodMonth == period && !m.IsBilled && m.ReadingKind == ReadingKind.Closing)
                .Select(m => (Reading: m, Source: t)))
            .ToList();

        if (ownCharged.Count == 0 && incoming.Count == 0)
        {
            return new ChargePlan(room, ChargeStatus.NoReadings,
                $"Chưa có chỉ số điện nước kỳ {BillingRules.PeriodLabel(period)} chưa tính tiền.", [], []);
        }
        if (room.RecipientOccupancyId is null)
        {
            return new ChargePlan(room, ChargeStatus.NoResident, "Phòng không có cư dân trong kỳ nên không có người nhận hóa đơn.", [], []);
        }
        var missing = Required(room).Where(type => !ownCharged.Any(m => m.UtilityType == type)).ToList();
        if (missing.Count > 0)
        {
            return new ChargePlan(room, ChargeStatus.MissingReading,
                $"Chưa có chỉ số {string.Join(", ", missing.Select(BillingRules.Label))} kỳ {BillingRules.PeriodLabel(period)}.", [], []);
        }

        var lines = new List<ChargeLine>();
        var noRate = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (reading, roomCode, houseId, fromTransfer) in ownCharged.Select(m => (m, room.RoomCode, room.MiniHouseId, false))
                     .Concat(incoming.Select(x => (x.Reading, x.Source.RoomCode, x.Source.MiniHouseId, true))))
        {
            if (TariffOf(tariffs[houseId], reading.UtilityType, period) is { } tariff)
            {
                lines.Add(new ChargeLine(reading, roomCode, tariff, fromTransfer));
            }
            else
            {
                noRate.Add(reading.UtilityType);
            }
        }
        if (noRate.Count > 0)
        {
            return new ChargePlan(room, ChargeStatus.MissingRate,
                $"Chưa cài đặt đơn giá {string.Join(", ", BillingRules.UtilityTypes.Where(noRate.Contains).Select(BillingRules.Label))} áp dụng cho kỳ {BillingRules.PeriodLabel(period)}.", [], []);
        }
        var bases = own.Where(m => m.ReadingKind == ReadingKind.Starting);
        return new ChargePlan(room, ChargeStatus.Ready, null, lines, lines.Select(l => l.Reading).Concat(bases).ToList());
    }

    /// <summary>
    /// The rate of a Mini-House for a utility in force during <paramref name="period"/>: the latest one starting on or
    /// before the last day of that month (BR-28). A new rate never rewrites issued bills: lines keep their price.
    /// </summary>
    public static UtilityTariff? TariffOf(IEnumerable<UtilityTariff> houseTariffs, string utilityType, string period)
    {
        var last = DateOnly.ParseExact(period + "-01", "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture).AddMonths(1).AddDays(-1);
        return houseTariffs.Where(t => t.UtilityType == utilityType && t.EffectiveFrom <= last).MaxBy(t => t.EffectiveFrom);
    }

    /// <summary>"Điện 10/2026: 1.490 → 1.640 kWh" (a move-out segment names the previous room).</summary>
    public static string Description(ChargeLine line)
    {
        var r = line.Reading;
        var name = r.UtilityType == UtilityType.Water ? "Nước" : "Điện";
        var segment = line.FromTransfer ? $" (phòng {line.RoomCode} trước khi chuyển)"
            : r.ReadingKind == ReadingKind.Closing ? " (chốt khi trả phòng)" : string.Empty;
        return $"{name} {BillingRules.PeriodLabel(r.PeriodMonth)}{segment}: {BillingRules.Number(r.PreviousIndex)} → "
               + $"{BillingRules.Number(r.CurrentIndex)} {BillingRules.Unit(r.UtilityType)}";
    }

    /// <summary>Utilities the room must have read: those with a meter installed (both when none is recorded).</summary>
    private static IEnumerable<string> Required(BillingRoomRow room)
    {
        var electricity = !string.IsNullOrWhiteSpace(room.ElectricMeterCode);
        var water = !string.IsNullOrWhiteSpace(room.WaterMeterCode);
        if (electricity || !water)
        {
            yield return UtilityType.Electricity;
        }
        if (water || !electricity)
        {
            yield return UtilityType.Water;
        }
    }
}
