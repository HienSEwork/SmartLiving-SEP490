using SmartLiving.Api.Common;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;
using SmartLiving.Infrastructure.Storage;

namespace SmartLiving.Api.Features.Maintenance;

/// <summary>Private photo of a maintenance request streamed to an authorised viewer. The caller disposes <see cref="Content"/>.</summary>
public sealed record MaintenanceAttachmentFile(Stream Content, string ContentType);

public sealed class GetMaintenanceAttachmentHandler(
    IFileStorage fileStorage, MaintenanceDetailService details)
{
    /// <exception cref="BusinessException">NOT_FOUND when the request is outside the caller's scope (BR-05), the photo is not one of its photos or the file is gone.</exception>
    public async Task<MaintenanceAttachmentFile> HandleAsync(Actor actor, Guid requestId, Guid attachmentId,
        CancellationToken cancellationToken)
    {
        // Same viewers as the request details (UC-47): report, progress and completion photos.
        var attachment = await details.GetVisibleAttachmentAsync(actor, requestId, attachmentId, cancellationToken);
        var content = await fileStorage.OpenReadAsync(attachment.FileUrl, cancellationToken) ?? throw BusinessException.NotFound("image");
        return new MaintenanceAttachmentFile(content, attachment.ContentType);
    }
}
