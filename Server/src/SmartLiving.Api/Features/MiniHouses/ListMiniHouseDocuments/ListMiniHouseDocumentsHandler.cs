using AutoMapper;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.MiniHouses;

public sealed class ListMiniHouseDocumentsHandler(
    MiniHouseAccessService access,
    IMiniHouseDocumentRepository documentRepository,
    IMapper mapper)
{
    public async Task<IReadOnlyList<MiniHouseDocumentResponse>> HandleAsync(
        Guid miniHouseId,
        Guid actorId,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        await access.GetManagedHouseAsync(miniHouseId, actorId, isAdmin, cancellationToken);

        var list = await documentRepository.ListByMiniHouseAsync(miniHouseId, cancellationToken);
        return mapper.Map<IReadOnlyList<MiniHouseDocumentResponse>>(list);
    }
}
