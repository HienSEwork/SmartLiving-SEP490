using AutoMapper;
using SmartLiving.BLL.DTOs.ServiceProviders;
using SmartLiving.BLL.Exceptions;
using SmartLiving.BLL.Services.Interfaces;
using SmartLiving.DAL.Models;
using SmartLiving.DAL.Repositories.Interfaces;

namespace SmartLiving.BLL.Services.Implementations;

public sealed class ServiceProviderService(IServiceProviderRepository serviceProviderRepository, IMapper mapper) : IServiceProviderService
{
    public async Task<IReadOnlyList<ServiceProviderResponse>> ListAsync(CancellationToken cancellationToken)
    {
        var entities = await serviceProviderRepository.FindAsync(p => p.Status == ProviderStatus.Approved, cancellationToken);
        return mapper.Map<List<ServiceProviderResponse>>(entities);
    }

    public async Task<ServiceProviderResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var entity = await serviceProviderRepository.GetByIdAsync(id, cancellationToken)
            ?? throw BusinessException.NotFound("service provider");
        return mapper.Map<ServiceProviderResponse>(entity);
    }
}
