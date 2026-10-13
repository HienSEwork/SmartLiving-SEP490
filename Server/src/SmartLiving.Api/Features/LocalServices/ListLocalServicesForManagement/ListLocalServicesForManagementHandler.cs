using AutoMapper;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.LocalServices;

public sealed class ListLocalServicesForManagementHandler(ILocalServiceRepository localServiceRepository, IMapper mapper)
{
    public async Task<IReadOnlyList<LocalServiceResponse>> HandleAsync(CancellationToken cancellationToken) =>
        mapper.Map<List<LocalServiceResponse>>((await localServiceRepository.GetAllAsync(cancellationToken)).OrderByDescending(s => s.UpdatedAt));
}
