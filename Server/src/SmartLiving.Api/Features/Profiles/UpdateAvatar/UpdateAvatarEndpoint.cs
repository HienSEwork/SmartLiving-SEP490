using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;

namespace SmartLiving.Api.Features.Profiles;

/// <summary>FE-02 UC-09 Update Avatar (multipart field <c>file</c>: JPEG, PNG or WebP up to 2 MB) (owner: AnNCH).</summary>
[ApiController]
[Tags("Profiles")]
[Route("api/v1/profile")]
[Authorize]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[Produces("application/json")]
public sealed class UpdateAvatarEndpoint(UpdateAvatarHandler handler) : ControllerBase
{
    [HttpPut("avatar")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(ProfileFiles.MaxUploadBytes)]
    [ProducesResponseType(typeof(ApiResponse<ProfileResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Handle(IFormFile? file, CancellationToken cancellationToken)
    {
        await using var content = file?.OpenReadStream() ?? Stream.Null;
        var upload = new FileUpload(content, file?.FileName ?? string.Empty, file?.Length ?? 0);
        return Ok(ApiResponse.Ok(await handler.HandleAsync(User.GetUserId(), upload, cancellationToken),
            "Your avatar has been updated."));
    }
}
