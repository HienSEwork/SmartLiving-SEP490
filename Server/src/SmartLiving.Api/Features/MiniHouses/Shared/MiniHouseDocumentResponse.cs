namespace SmartLiving.Api.Features.MiniHouses;

/// <summary>FE-03 / FE-20 Mini-House verification document.</summary>
public sealed record MiniHouseDocumentResponse(
    Guid Id,
    Guid MiniHouseId,
    string Kind,
    string FileUrl,
    Guid UploadedBy,
    DateTime UploadedAt);
