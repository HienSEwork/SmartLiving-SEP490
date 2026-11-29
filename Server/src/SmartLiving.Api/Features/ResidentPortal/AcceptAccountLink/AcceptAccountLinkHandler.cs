namespace SmartLiving.Api.Features.ResidentPortal;

public sealed class AcceptAccountLinkHandler(AccountLinkService links)
{
    public Task<MyAccountLinkResponse> HandleAsync(Guid residentId, Guid userId, CancellationToken cancellationToken) =>
        links.AcceptAsync(residentId, userId, cancellationToken);
}
