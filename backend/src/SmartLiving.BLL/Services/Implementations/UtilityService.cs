using AutoMapper;
using SmartLiving.BLL.DTOs.Utilities;
using SmartLiving.BLL.Exceptions;
using SmartLiving.BLL.Services.Interfaces;
using SmartLiving.DAL.Repositories.Interfaces;

namespace SmartLiving.BLL.Services.Implementations;

public sealed class UtilityService(IMeterReadingRepository meterReadingRepository, IMapper mapper) : IUtilityService
{
    public async Task<IReadOnlyList<MeterReadingResponse>> ListAsync(CancellationToken cancellationToken)
    {
        var entities = await meterReadingRepository.GetAllAsync(cancellationToken);
        return mapper.Map<List<MeterReadingResponse>>(entities);
    }

    public async Task<MeterReadingResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var entity = await meterReadingRepository.GetByIdAsync(id, cancellationToken)
            ?? throw BusinessException.NotFound("meter reading");
        return mapper.Map<MeterReadingResponse>(entity);
    }
}
