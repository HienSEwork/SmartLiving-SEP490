namespace SmartLiving.Api.Features.ResidentPortal;

public sealed class GetMyHomeHandler(MyHomeService home)
{
    public Task<MyHomeResponse> HandleAsync(Guid userId, CancellationToken cancellationToken) => home.GetHomeAsync(userId, cancellationToken);
}
