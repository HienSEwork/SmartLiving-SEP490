namespace SmartLiving.Api.Features.Maintenance;

/// <summary>Image uploaded with a request, a progress update or a completion report. The caller owns <see cref="Content"/>.</summary>
public sealed record UploadedFile(string FileName, string ContentType, long Length, Stream Content);

/// <summary>Optional reason when cancelling a request (UC-49) or an assignment (UC-54).</summary>
public sealed record CancelReasonRequest(string? Reason);
