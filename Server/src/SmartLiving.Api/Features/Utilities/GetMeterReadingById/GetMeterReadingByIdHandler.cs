using AutoMapper;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Utilities;

public sealed class GetMeterReadingByIdHandler(IMeterReadingRepository meterReadingRepository, IMapper mapper)
{
    public async Task<MeterReadingResponse> HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        var entity = await meterReadingRepository.GetByIdAsync(id, cancellationToken)
            ?? throw BusinessException.NotFound("meter reading");
        return mapper.Map<MeterReadingResponse>(entity);
    }
}
