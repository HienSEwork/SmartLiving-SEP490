using AutoMapper;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Utilities;

public sealed class ListMeterReadingsHandler(IMeterReadingRepository meterReadingRepository, IMapper mapper)
{
    public async Task<IReadOnlyList<MeterReadingResponse>> HandleAsync(CancellationToken cancellationToken)
    {
        var entities = await meterReadingRepository.GetAllAsync(cancellationToken);
        return mapper.Map<List<MeterReadingResponse>>(entities);
    }
}
