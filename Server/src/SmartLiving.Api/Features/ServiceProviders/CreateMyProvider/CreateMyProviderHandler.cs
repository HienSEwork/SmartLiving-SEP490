using AutoMapper;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;
using ServiceProvider = SmartLiving.Domain.Entities.ServiceProvider;

namespace SmartLiving.Api.Features.ServiceProviders;

public sealed class CreateMyProviderHandler(
    IServiceProviderRepository serviceProviderRepository, IUnitOfWork unitOfWork, IMapper mapper, TimeProvider clock)
{
    public async Task<ServiceProviderResponse> HandleAsync(Guid userId, SaveProviderProfileRequest request, CancellationToken cancellationToken)
    {
        ServiceProviderRules.Validate(request);
        if (await serviceProviderRepository.AnyAsync(p => p.UserId == userId, cancellationToken)) throw ServiceProviderRules.Duplicate();
        var now = clock.GetUtcNow().UtcDateTime;
        var entity = new ServiceProvider(Guid.NewGuid(), userId, request.BusinessName.Trim(), request.Phone.Trim(),
            request.Address.Trim(), request.Latitude, request.Longitude, now);
        ServiceProviderRules.Apply(entity, request, now);
        await serviceProviderRepository.AddAsync(entity, cancellationToken);
        try { await unitOfWork.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 })
        { throw ServiceProviderRules.Duplicate(); }
        return mapper.Map<ServiceProviderResponse>(entity);
    }
}
