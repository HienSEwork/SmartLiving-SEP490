using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.ServiceProviders;

/// <summary>Photos of one kind: <c>Storefront</c> (1 to 2) or <c>Closeup</c> (2 to 4), JPEG/PNG/WebP of 5 MB each.</summary>
public sealed class UploadProviderPhotosForm
{
    public string? Kind { get; set; }
    public IFormFileCollection? Images { get; set; }
}

/// <summary>FE-17 The provider uploads photos of the business (owner: VinhLT).</summary>
[ApiController]
[Tags("ServiceProviders")]
[Route("api/v1/providers")]
[Authorize]
[Authorize(Roles = AppRoles.Provider)]
[Produces("application/json")]
public sealed class UploadProviderPhotosEndpoint(UploadProviderPhotosHandler handler) : ControllerBase
{
    [HttpPost("me/photos")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(25 * 1024 * 1024)]
    public async Task<IActionResult> Handle([FromForm] UploadProviderPhotosForm form, CancellationToken ct) =>
        Ok(ApiResponse.Ok(await ProviderImageSignature.WithUploadsAsync(form.Images, uploads => handler.HandleAsync(User.GetUserId(), form.Kind, uploads, ct))));
}
