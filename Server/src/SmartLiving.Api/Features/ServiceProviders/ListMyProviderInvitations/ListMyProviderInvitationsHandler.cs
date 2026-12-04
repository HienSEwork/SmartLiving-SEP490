using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.ServiceProviders;

/// <summary>FE-17: the invitation codes the caller issued, newest first, with the provider that used each one.</summary>
public sealed class ListMyProviderInvitationsHandler(
    IGenericRepository<ProviderInvitation> invitations, IServiceProviderRepository providers, TimeProvider clock)
{
    public async Task<IReadOnlyList<ProviderInvitationResponse>> HandleAsync(Guid userId, CancellationToken cancellationToken)
    {
        var mine = await invitations.FindAsync(i => i.InvitedBy == userId, cancellationToken);
        var usedIds = mine.Where(i => i.UsedByProviderId.HasValue).Select(i => i.UsedByProviderId!.Value).ToHashSet();
        var names = usedIds.Count == 0 ? new Dictionary<Guid, string>()
            : (await providers.FindAsync(p => usedIds.Contains(p.Id), cancellationToken)).ToDictionary(p => p.Id, p => p.BusinessName);
        var now = clock.GetUtcNow().UtcDateTime;
        return mine.OrderByDescending(i => i.CreatedAt).Select(i => new ProviderInvitationResponse(i.Id, i.Code, i.Note,
            i.Status == InvitationStatus.Pending && i.ExpiresAt <= now ? "Expired" : i.Status, i.CreatedAt, i.ExpiresAt, i.UsedAt,
            i.UsedByProviderId is { } id && names.TryGetValue(id, out var name) ? name : null)).ToList();
    }
}
