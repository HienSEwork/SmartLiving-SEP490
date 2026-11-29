namespace SmartLiving.Api.Features.ResidentPortal;

public sealed class DeclineAccountLinkHandler(AccountLinkService links)
{
    public Task HandleAsync(Guid residentId, Guid userId, CancellationToken cancellationToken) =>
        links.DeclineAsync(residentId, userId, cancellationToken);
}
