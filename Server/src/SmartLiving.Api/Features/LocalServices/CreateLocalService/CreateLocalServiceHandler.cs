using AutoMapper;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.LocalServices;

public sealed class CreateLocalServiceHandler(
    ILocalServiceRepository localServiceRepository, LocalServiceAccessService access, ServicePhotoService photos, IUnitOfWork unitOfWork, IMapper mapper, TimeProvider clock)
{
    public async Task<LocalServiceResponse> HandleAsync(Guid userId, SaveLocalServiceRequest request, CancellationToken cancellationToken)
    {
        var provider = await access.GetOwnProviderAsync(userId, cancellationToken);
        // The business profile comes first: services can only be created once it has been approved.
        if (provider.Status != ProviderStatus.Approved)
            throw LocalServiceRules.Conflict("Hồ sơ nhà cung cấp phải được duyệt trước khi tạo dịch vụ.");
        await access.ValidateAsync(request, provider.Id, null, cancellationToken);
        var now = clock.GetUtcNow().UtcDateTime;
        var entity = new LocalService(Guid.NewGuid(), provider.Id, LocalServiceRules.Categories(request)[0], request.Name.Trim(),
            LocalServiceRules.Clean(request.Description), request.PriceFrom, request.PriceTo, LocalServiceRules.Clean(request.OpeningHours), now);
        LocalServiceRules.Apply(entity, request, now);
        await localServiceRepository.AddAsync(entity, cancellationToken);
        await photos.ApplyAsync(entity, request.PhotoIds, now, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return mapper.Map<LocalServiceResponse>(entity);
    }
}
