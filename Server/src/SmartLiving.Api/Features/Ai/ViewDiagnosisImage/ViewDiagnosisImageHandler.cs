using SmartLiving.Api.Common;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;
using SmartLiving.Infrastructure.Storage;

namespace SmartLiving.Api.Features.Ai;

public sealed record DiagnosisImage(Stream Content, string ContentType);

public sealed class ViewDiagnosisImageHandler(
    ViewTroubleshootingGuidanceHandler guidance,
    IAiDiagnosisRepository diagnoses,
    IFileStorage storage)
{
    public async Task<DiagnosisImage> HandleAsync(Actor actor, Guid id, CancellationToken cancellationToken)
    {
        await guidance.HandleAsync(actor, id, cancellationToken);
        var diagnosis = await diagnoses.GetByIdAsync(id, cancellationToken) ?? throw BusinessException.NotFound("AI diagnosis");
        var content = await storage.OpenReadAsync(diagnosis.ImageUrl, cancellationToken) ?? throw BusinessException.NotFound("image");
        return new DiagnosisImage(content, TypeOf(diagnosis.ImageUrl));
    }

    private static string TypeOf(string path) => Path.GetExtension(path).ToUpperInvariant() switch
    {
        ".PNG" => "image/png",
        ".WEBP" => "image/webp",
        _ => "image/jpeg",
    };
}
