using AutoMapper;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.LocalServices;

/// <summary>A listing of a station the owner invited, with the station's name.</summary>
public sealed record SponsoredLocalServiceResponse(LocalServiceResponse Service, string ProviderName, string ProviderAddress);

/// <summary>
/// FE-18: every active listing of the stations the signed-in owner invited, those waiting for the owner's confirmation
/// first, then the most recently changed.
/// </summary>
public sealed class ListSponsoredLocalServicesHandler(
    IServiceProviderRepository providers, ILocalServiceRepository listings, IMapper mapper)
{
    public async Task<IReadOnlyList<SponsoredLocalServiceResponse>> HandleAsync(Guid ownerId, CancellationToken cancellationToken)
    {
        var invited = (await providers.FindAsync(p => p.InvitedBy == ownerId, cancellationToken)).ToDictionary(p => p.Id);
        if (invited.Count == 0) return [];
        var ids = invited.Keys.ToList();
        var items = await listings.FindAsync(s => ids.Contains(s.ProviderId) && s.IsActive, cancellationToken);
        return items
            .OrderBy(s => s.PublishStatus == PublishStatus.AwaitingSponsor ? 0 : 1).ThenByDescending(s => s.UpdatedAt)
            .Select(s => new SponsoredLocalServiceResponse(mapper.Map<LocalServiceResponse>(s),
                invited[s.ProviderId].BusinessName, invited[s.ProviderId].Address))
            .ToList();
    }
}
