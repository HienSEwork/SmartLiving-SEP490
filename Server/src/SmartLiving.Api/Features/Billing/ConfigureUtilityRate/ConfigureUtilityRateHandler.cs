using System.Globalization;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Billing;

public sealed class ConfigureUtilityRateHandler(IUtilityTariffRepository tariffs, BillingService billing)
{
    /// <summary>
    /// Sets the rate from the first day of the chosen month (BR-28): the same month as the latest rate corrects it, a
    /// later month starts a new rate and ends the previous one the day before. Issued bills keep their price; periods
    /// not billed yet use the rate of their own month. The change is audited.
    /// </summary>
    /// <exception cref="BusinessException">
    /// MSG02 / MSG03 for a missing or invalid field (price not a positive whole number of VND or above the limit, month
    /// out of range or before the latest rate), NOT_FOUND for a Mini-House that is not the owner's active one (BR-05).
    /// </exception>
    public async Task<IReadOnlyList<UtilityRateResponse>> HandleAsync(Actor actor, ConfigureUtilityRateRequest request,
        CancellationToken cancellationToken)
    {
        if (request.MiniHouseId is not { } houseId)
        {
            throw BillingRules.Required("miniHouseId", "Vui lòng chọn nhà trọ.");
        }
        var type = BillingRules.Type(request.UtilityType);
        var label = BillingRules.Label(type);
        var price = Price(request.UnitPrice, type, label);
        var today = billing.Today;
        var current = new DateOnly(today.Year, today.Month, 1);
        var start = Month(request.EffectiveFrom, current);

        var houses = await tariffs.ListOwnerHousesAsync(actor.UserId, cancellationToken);
        var house = houses.FirstOrDefault(h => h.Id == houseId) ?? throw BusinessException.NotFound("mini-house");

        var list = await tariffs.ListTrackedAsync(houseId, type, cancellationToken);
        var next = current.AddMonths(1);
        if (start < next && list.Exists(t => t.EffectiveFrom <= current))
        {
            throw BillingRules.Invalid("effectiveFrom",
                $"Đơn giá mới chỉ áp dụng từ tháng {next:MM/yyyy} trở đi: tháng này vẫn tính theo đơn giá cũ đã báo cho cư dân.");
        }
        var replaced = list.Where(t => t.EffectiveFrom > current && t.EffectiveFrom != start).ToList();
        foreach (var upcoming in replaced)
        {
            tariffs.Remove(upcoming);
            list.Remove(upcoming);
        }
        var latest = list.Count == 0 ? null : list[^1];
        if (replaced.Count > 0)
        {
            latest?.Reopen();
        }
        var latestMonth = latest is null ? (DateOnly?)null : new DateOnly(latest.EffectiveFrom.Year, latest.EffectiveFrom.Month, 1);
        if (latestMonth is { } from && start < from)
        {
            throw BillingRules.Invalid("effectiveFrom",
                $"Đơn giá {label} hiện có áp dụng từ tháng {from:MM/yyyy}. Đơn giá mới phải áp dụng từ tháng đó trở đi.");
        }

        var unit = BillingRules.Unit(type);
        string detail;
        if (latest is not null && latestMonth == start)
        {
            detail = string.Create(CultureInfo.InvariantCulture,
                $"{house.Name}: {type} rate from {start:yyyy-MM} corrected {latest.UnitPrice:0} -> {price:0} VND/{unit}.");
            latest.ChangePrice(price);
        }
        else
        {
            latest?.EndOn(start.AddDays(-1));
            await tariffs.AddAsync(new UtilityTariff(Guid.NewGuid(), houseId, type, price, BillingRules.StoredUnit(type), start,
                actor.UserId, billing.Now), cancellationToken);
            detail = string.Create(CultureInfo.InvariantCulture, $"{house.Name}: {type} rate {price:0} VND/{unit} from {start:yyyy-MM}")
                     + (latest is null ? "." : string.Create(CultureInfo.InvariantCulture, $" (was {latest.UnitPrice:0})."));
        }
        if (replaced.Count > 0)
        {
            detail += string.Create(CultureInfo.InvariantCulture,
                $" Replaced the upcoming rate from {string.Join(", ", replaced.Select(t => t.EffectiveFrom.ToString("yyyy-MM", CultureInfo.InvariantCulture)))}.");
        }
        await billing.AuditAsync(actor, BillingAuditAction.ConfigureRate, nameof(UtilityTariff), houseId, detail, cancellationToken);
        await billing.SaveAsync(cancellationToken);

        var all = await tariffs.ListForMiniHousesAsync(houses.Select(h => h.Id).ToList(), cancellationToken);
        return ListUtilityRatesHandler.ToResponses(houses, all, today);
    }

    /// <summary>Required whole number of VND, above 0 and at most the limit of the utility.</summary>
    private static decimal Price(decimal? value, string type, string label)
    {
        if (value is not { } price)
        {
            throw BillingRules.Required("unitPrice", $"Vui lòng nhập đơn giá {label}.");
        }
        var max = BillingRules.MaxPrice(type);
        if (price <= 0 || price > max)
        {
            throw BillingRules.Invalid("unitPrice",
                $"Đơn giá {label} phải lớn hơn 0 và không quá {BillingRules.Number(max)} đ/{BillingRules.Unit(type)}.");
        }
        if (price != decimal.Truncate(price))
        {
            throw BillingRules.Invalid("unitPrice", "Đơn giá phải là số tiền nguyên (đồng).");
        }
        return price;
    }

    /// <summary>First day of the <c>yyyy-MM</c> month (this month when empty), at most 12 months back or ahead.</summary>
    private static DateOnly Month(string? value, DateOnly current)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return current;
        }
        if (!DateOnly.TryParseExact(value.Trim() + "-01", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var start))
        {
            throw BillingRules.Invalid("effectiveFrom", "Tháng áp dụng không hợp lệ (định dạng tháng/năm).");
        }
        var first = current;
        var last = current.AddMonths(BillingRules.MaxRateMonthsAhead);
        if (start < first || start > last)
        {
            throw BillingRules.Invalid("effectiveFrom",
                string.Create(CultureInfo.InvariantCulture, $"Tháng áp dụng phải từ {first:MM/yyyy} đến {last:MM/yyyy}."));
        }
        return start;
    }
}
