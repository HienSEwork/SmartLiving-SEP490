using SmartLiving.Domain.Constants;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.ServiceProviders;

/// <summary>Photos of a profile: public once approved, otherwise only for the provider itself and administrators.</summary>
public sealed class ListProviderPhotosHandler(IServiceProviderRepository providers, IGenericRepository<ProviderPhoto> photos)
{
    public async Task<IReadOnlyList<ProviderPhotoResponse>> HandleAsync(Guid userId, string role, Guid? providerId, CancellationToken cancellationToken)
    {
        SmartLiving.Domain.Entities.ServiceProvider? provider;
        if (providerId is null)
        {
            var mine = await providers.FindAsync(p => p.UserId == userId, cancellationToken);
            provider = mine.Count > 0 ? mine[0] : null;
        }
        else provider = await providers.GetByIdAsync(providerId.Value, cancellationToken);
        var allowed = provider is not null && (provider.Status == ProviderStatus.Approved || role == AppRoles.Admin || provider.UserId == userId);
        if (!allowed) throw ServiceProviderRules.NotFound();
        return (await photos.FindAsync(p => p.ProviderId == provider!.Id, cancellationToken))
            .OrderBy(p => p.Kind == ProviderPhotoKind.Storefront ? 0 : 1).ThenBy(p => p.CreatedAt)
            .Select(p => new ProviderPhotoResponse(p.Id, p.Kind, p.CreatedAt)).ToList();
    }
}
