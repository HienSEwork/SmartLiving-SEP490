using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Profiles;

/// <summary>FE-02 UC-10 Upload Identity Documents (multipart fields <c>docType</c>, <c>file</c>: JPEG, PNG or PDF up to 5 MB) (owner: AnNCH).</summary>
[ApiController]
[Tags("Profiles")]
[Route("api/v1/profile")]
[Authorize]
[Authorize(Roles = AppRoles.Resident)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[Produces("application/json")]
public sealed class UploadIdentityDocumentEndpoint(UploadIdentityDocumentHandler handler) : ControllerBase
{
    [HttpPost("identity-documents")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(ProfileFiles.MaxUploadBytes)]
    [ProducesResponseType(typeof(ApiResponse<IdentityDocumentResponse>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Handle([FromForm] string? docType, IFormFile? file, CancellationToken cancellationToken)
    {
        await using var content = file?.OpenReadStream() ?? Stream.Null;
        var upload = new FileUpload(content, file?.FileName ?? string.Empty, file?.Length ?? 0);
        var document = await handler.HandleAsync(User.GetUserId(), docType, upload, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse.Ok(document, document.RequiresReview
            ? "Đã gửi CCCD mới. CCCD sẽ được dùng sau khi chủ trọ xác minh."
            : "Đã tải lên giấy tờ tuỳ thân."));
    }
}
