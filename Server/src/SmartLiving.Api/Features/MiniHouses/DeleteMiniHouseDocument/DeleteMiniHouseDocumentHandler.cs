using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.MiniHouses;

public sealed class DeleteMiniHouseDocumentHandler(
    MiniHouseAccessService access,
    IMiniHouseDocumentRepository documentRepository)
{
    public async Task HandleAsync(
        Guid miniHouseId,
        Guid documentId,
        Guid actorId,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        await access.GetManagedHouseAsync(miniHouseId, actorId, isAdmin, cancellationToken);

        var document = await documentRepository.GetByIdAsync(documentId, cancellationToken)
            ?? throw BusinessException.NotFound("MiniHouseDocument");

        if (document.MiniHouseId != miniHouseId)
        {
            throw BusinessException.NotFound("MiniHouseDocument");
        }

        documentRepository.Remove(document);
        await access.SaveAsync(cancellationToken);
    }
}
