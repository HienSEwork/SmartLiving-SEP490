using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.ServiceReviews;

/// <summary>Photos of a review, up to 3 JPEG/PNG/WebP of 5 MB each (multipart form field <c>images</c>).</summary>
public sealed class UploadReviewImagesForm
{
    public IFormFileCollection? Images { get; set; }

    /// <summary>Send <c>clear=true</c> without files to remove every photo: a multipart body needs at least one field.</summary>
    public bool? Clear { get; set; }
}

/// <summary>FE-18 A resident attaches photos to their own review (owner: VinhLT).</summary>
[ApiController]
[Tags("ServiceReviews")]
[Route("api/v1/local-services")]
[Authorize]
[Authorize(Roles = AppRoles.Resident)]
[Produces("application/json")]
public sealed class UploadReviewImagesEndpoint(UploadReviewImagesHandler handler) : ControllerBase
{
    [HttpPost("{id:guid}/reviews/images")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(20 * 1024 * 1024)]
    public async Task<IActionResult> Handle(Guid id, [FromForm] UploadReviewImagesForm form, CancellationToken ct) =>
        Ok(ApiResponse.Ok(await ReviewImageSignature.WithUploadsAsync(form.Images, uploads => handler.HandleAsync(User.GetUserId(), id, uploads, ct))));
}
