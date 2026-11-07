using System.Globalization;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Billing;

public sealed class ListUtilityRatesHandler(IUtilityTariffRepository tariffs, BillingService billing)
{
    /// <summary>The current (and next, if already set) electricity and water rate of each active Mini-House of the owner.</summary>
    public async Task<IReadOnlyList<UtilityRateResponse>> HandleAsync(Actor actor, CancellationToken cancellationToken)
    {
        var houses = await tariffs.ListOwnerHousesAsync(actor.UserId, cancellationToken);
        var list = await tariffs.ListForMiniHousesAsync(houses.Select(h => h.Id).ToList(), cancellationToken);
        return ToResponses(houses, list, billing.Today);
    }

    /// <summary>One row per Mini-House and utility, electricity first.</summary>
    public static IReadOnlyList<UtilityRateResponse> ToResponses(IEnumerable<TariffHouseRow> houses, IEnumerable<UtilityTariff> tariffs, DateOnly today)
    {
        var byHouse = tariffs.ToLookup(t => (t.MiniHouseId, t.UtilityType));
        return houses
            .SelectMany(h => BillingRules.UtilityTypes.Select(type =>
            {
                var list = byHouse[(h.Id, type)].OrderBy(t => t.EffectiveFrom).ToList();
                var current = list.LastOrDefault(t => t.EffectiveFrom <= today);
                var upcoming = list.Find(t => t.EffectiveFrom > today);
                return new UtilityRateResponse(h.Id, h.Name, type, BillingRules.Unit(type), current?.UnitPrice, Month(current),
                    upcoming?.UnitPrice, Month(upcoming));
            }))
            .ToList();
    }

    private static string? Month(UtilityTariff? tariff) => tariff?.EffectiveFrom.ToString("yyyy-MM", CultureInfo.InvariantCulture);
}
