namespace SmartLiving.Api.Features.ServiceProviders;

public sealed class ResumeMyProviderHandler(ServiceProviderAccessService access)
{
    public async Task<ServiceProviderResponse> HandleAsync(Guid userId, CancellationToken cancellationToken) =>
        await access.ResumeAsync(await access.GetMineAsync(userId, cancellationToken), cancellationToken);
}
