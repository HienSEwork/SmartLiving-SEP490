using AutoMapper;
using SmartLiving.BLL.DTOs.LocalServices;
using SmartLiving.BLL.Exceptions;
using SmartLiving.BLL.Services.Interfaces;
using SmartLiving.DAL.Models;
using SmartLiving.DAL.Repositories.Interfaces;

namespace SmartLiving.BLL.Services.Implementations;

public sealed class LocalServiceService(ILocalServiceRepository localServiceRepository, IMapper mapper) : ILocalServiceService
{
    public async Task<IReadOnlyList<LocalServiceResponse>> ListAsync(CancellationToken cancellationToken)
    {
        var entities = await localServiceRepository.FindAsync(s => s.IsActive && s.PublishStatus == PublishStatus.Published, cancellationToken);
        return mapper.Map<List<LocalServiceResponse>>(entities);
    }

    public async Task<LocalServiceResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var entity = await localServiceRepository.GetByIdAsync(id, cancellationToken)
            ?? throw BusinessException.NotFound("local service");
        return mapper.Map<LocalServiceResponse>(entity);
    }
}
