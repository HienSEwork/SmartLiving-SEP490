using SmartLiving.Domain.Exceptions;

namespace SmartLiving.Api.Features.LocalServices;

public sealed class ListServicePhotosHandler(LocalServiceAccessService access, ServicePhotoService photos)
{
    public async Task<IReadOnlyList<ServicePhotoResponse>> HandleAsync(Guid userId, string role, Guid serviceId, CancellationToken cancellationToken)
    {
        var service = await access.GetListingAsync(serviceId, cancellationToken);
        if (!await photos.CanSeeAsync(service.ProviderId, service.Id, userId, role, cancellationToken)) throw BusinessException.NotFound("local service");
        return (await photos.ListAsync(serviceId, cancellationToken)).Select(p => new ServicePhotoResponse(p.Id)).ToList();
    }
}
