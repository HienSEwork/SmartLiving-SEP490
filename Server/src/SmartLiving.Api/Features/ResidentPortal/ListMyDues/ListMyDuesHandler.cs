namespace SmartLiving.Api.Features.ResidentPortal;

public sealed class ListMyDuesHandler(MyHomeService home)
{
    public Task<IReadOnlyList<MyDueResponse>> HandleAsync(Guid userId, CancellationToken cancellationToken) => home.ListDuesAsync(userId, cancellationToken);
}
