using AutoMapper;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Profiles;

public sealed class ListIdentityDocumentsHandler(IIdentityDocumentRepository identityDocumentRepository, IMapper mapper)
{
    public async Task<IReadOnlyList<IdentityDocumentResponse>> HandleAsync(Guid userId, CancellationToken cancellationToken)
    {
        var documents = await identityDocumentRepository.FindAsync(d => d.UserId == userId, cancellationToken);
        return mapper.Map<List<IdentityDocumentResponse>>(documents.OrderByDescending(d => d.UploadedAt));
    }
}
