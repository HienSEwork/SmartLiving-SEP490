namespace SmartLiving.Api.Features.ResidentPortal;

public sealed class RemoveAccountLinkHandler(AccountLinkService links)
{
    public Task HandleAsync(Guid residentId, Guid userId, CancellationToken cancellationToken) =>
        links.RemoveAsync(residentId, userId, cancellationToken);
}
