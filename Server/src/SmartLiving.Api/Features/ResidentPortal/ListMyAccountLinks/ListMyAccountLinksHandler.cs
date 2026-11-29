namespace SmartLiving.Api.Features.ResidentPortal;

public sealed class ListMyAccountLinksHandler(AccountLinkService links)
{
    public Task<IReadOnlyList<MyAccountLinkResponse>> HandleAsync(Guid userId, CancellationToken cancellationToken) =>
        links.ListAsync(userId, cancellationToken);
}
