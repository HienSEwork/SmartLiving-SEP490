namespace SmartLiving.Api.Features.Maintenance;

/// <summary>
/// Image uploaded with a request, a progress update or a completion report. The caller owns <see cref="Content"/>.
/// <see cref="DetectedType"/> is the image type recognised from the file content (null when it is not a JPEG, PNG or WebP);
/// <see cref="FileName"/> and <see cref="ContentType"/> come from the client and are not trusted.
/// </summary>
public sealed record UploadedFile(string FileName, string ContentType, long Length, Stream Content, string? DetectedType = null);

/// <summary>Optional reason when cancelling a request (UC-49) or an assignment (UC-54).</summary>
public sealed record CancelReasonRequest(string? Reason);
