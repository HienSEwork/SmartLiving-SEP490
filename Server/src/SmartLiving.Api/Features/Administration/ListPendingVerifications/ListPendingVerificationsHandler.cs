using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Administration;

/// <summary>
/// UC-95 review queue: every Mini-House and service provider profile waiting for a decision, oldest first (first come,
/// first served). Read-only; the decision itself stays with the owning feature (POST /minihouses/{id}/review,
/// POST /providers/{id}/review).
/// </summary>
public sealed class ListPendingVerificationsHandler(
    IMiniHouseRepository miniHouses,
    IMiniHouseDocumentRepository documents,
    IServiceProviderRepository providers,
    IUserRepository users,
    TimeProvider clock)
{
    public const int MaxPageSize = 100;

    public async Task<PendingVerificationPage> HandleAsync(ListPendingVerificationsQuery query, CancellationToken cancellationToken)
    {
        if (query.Page < 1)
        {
            throw new BusinessException(ErrorKind.Validation, "MSG03", "Số trang phải từ 1 trở lên.", "page");
        }
        if (query.PageSize is < 1 or > MaxPageSize)
        {
            throw new BusinessException(ErrorKind.Validation, "MSG03", $"Số dòng mỗi trang phải từ 1 đến {MaxPageSize}.", "pageSize");
        }
        var type = query.Type?.Trim();
        var wantHouses = string.IsNullOrEmpty(type) || type.Equals(VerificationType.MiniHouse, StringComparison.OrdinalIgnoreCase);
        var wantProviders = string.IsNullOrEmpty(type) || type.Equals(VerificationType.ServiceProvider, StringComparison.OrdinalIgnoreCase);
        if (!wantHouses && !wantProviders)
        {
            throw new BusinessException(ErrorKind.Validation, "MSG03", "Loại hồ sơ phải là MiniHouse hoặc ServiceProvider.", "type");
        }

        var rows = new List<(string Type, Guid Id, string Name, string Address, Guid Owner, DateTime SubmittedAt, int Documents)>();
        if (wantHouses)
        {
            foreach (var house in await miniHouses.FindAsync(h => h.VerificationStatus == VerificationStatus.Pending, cancellationToken))
            {
                var count = await documents.CountByMiniHouseAsync(house.Id, cancellationToken);
                // Submitting sets UpdatedAt, and the file is frozen while Pending, so it is the submission time.
                rows.Add((VerificationType.MiniHouse, house.Id, house.Name, FullAddress(house), house.OwnerId, house.UpdatedAt, count));
            }
        }
        if (wantProviders)
        {
            foreach (var provider in await providers.FindAsync(p => p.Status == ProviderStatus.Pending, cancellationToken))
            {
                rows.Add((VerificationType.ServiceProvider, provider.Id, provider.BusinessName, provider.Address, provider.UserId, provider.UpdatedAt, 0));
            }
        }

        var ordered = rows.OrderBy(r => r.SubmittedAt).ThenBy(r => r.Name, StringComparer.Ordinal).ThenBy(r => r.Id).ToList();
        var pageRows = ordered.Skip((query.Page - 1) * query.PageSize).Take(query.PageSize).ToList();
        var ownerIds = pageRows.Select(r => r.Owner).Distinct().ToList();
        var owners = (await users.FindAsync(u => ownerIds.Contains(u.Id), cancellationToken)).ToDictionary(u => u.Id);
        var now = clock.GetUtcNow().UtcDateTime;

        var items = pageRows.Select(r => new PendingVerificationResponse(
            r.Type, r.Id, r.Name, r.Address, r.Owner,
            owners.TryGetValue(r.Owner, out var owner) ? owner.DisplayName : null,
            owner?.Email,
            r.SubmittedAt,
            Math.Max(0, (int)(now - r.SubmittedAt).TotalDays),
            r.Documents)).ToList();
        return new PendingVerificationPage(items, query.Page, query.PageSize, ordered.Count);
    }

    private static string FullAddress(MiniHouse house) =>
        string.Join(", ", new[] { house.Address, house.Ward, house.District, house.City }.Where(p => !string.IsNullOrWhiteSpace(p)));
}
