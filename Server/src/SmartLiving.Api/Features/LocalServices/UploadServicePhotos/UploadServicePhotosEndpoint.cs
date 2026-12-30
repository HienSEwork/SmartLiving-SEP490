using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.LocalServices;

/// <summary>One to five JPEG, PNG or WebP photos of 5 MB each.</summary>
public sealed class UploadServicePhotosForm
{
    public IFormFileCollection? Images { get; set; }
}

/// <summary>FE-18 The provider uploads photos to use in one of its services (owner: VinhLT).</summary>
[ApiController]
[Tags("LocalServices")]
[Route("api/v1/local-services")]
[Authorize]
[Authorize(Roles = AppRoles.Provider)]
[Produces("application/json")]
public sealed class UploadServicePhotosEndpoint(UploadServicePhotosHandler handler) : ControllerBase
{
    [HttpPost("photos")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(30 * 1024 * 1024)]
    public async Task<IActionResult> Handle([FromForm] UploadServicePhotosForm form, CancellationToken ct) =>
        Ok(ApiResponse.Ok(await ServicePhotoSignature.WithUploadsAsync(form.Images, uploads => handler.HandleAsync(User.GetUserId(), uploads, ct))));
}
