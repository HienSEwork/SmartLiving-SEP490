using AutoMapper;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.ServiceProviders;

public sealed class ListProvidersForManagementHandler(IServiceProviderRepository serviceProviderRepository, IUserRepository users, IMapper mapper)
{
    /// <summary>Every profile, with the name of the owner or administrator who invited it so reviewers know who vouches for it.</summary>
    public async Task<IReadOnlyList<ServiceProviderResponse>> HandleAsync(CancellationToken cancellationToken)
    {
        var profiles = mapper.Map<List<ServiceProviderResponse>>(await serviceProviderRepository.GetAllAsync(cancellationToken));
        var inviterIds = profiles.Where(p => p.InvitedBy.HasValue).Select(p => p.InvitedBy!.Value).ToHashSet();
        if (inviterIds.Count == 0) return profiles;
        var names = (await users.FindAsync(u => inviterIds.Contains(u.Id), cancellationToken)).ToDictionary(u => u.Id, u => u.DisplayName);
        return profiles.Select(p => p.InvitedBy is { } id && names.TryGetValue(id, out var name) ? p with { InvitedByName = name } : p).ToList();
    }
}
