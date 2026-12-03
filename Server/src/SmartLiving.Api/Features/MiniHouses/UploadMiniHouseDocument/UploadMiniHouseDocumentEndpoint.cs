using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.MiniHouses;

/// <summary>FE-03 Upload verification document for Mini-House (owner: HienNN).</summary>
[ApiController]
[Tags("MiniHouses")]
[Route("api/v1/minihouses/{id:guid}/documents")]
[Authorize(Roles = AppRoles.OwnerOrAdmin)]
[Produces("application/json")]
public sealed class UploadMiniHouseDocumentEndpoint(UploadMiniHouseDocumentHandler handler) : ControllerBase
{
    [HttpPost]
    [RequestSizeLimit(MiniHouseFiles.MaxUploadBytes)]
    [ProducesResponseType(typeof(ApiResponse<MiniHouseDocumentResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Handle(
        Guid id,
        [FromForm] string? kind,
        [FromForm] string? fileUrl,
        IFormFile? file,
        CancellationToken cancellationToken)
    {
        var doc = await handler.HandleAsync(
            id,
            kind,
            fileUrl,
            file,
            User.GetUserId(),
            User.IsInRole(AppRoles.Admin),
            cancellationToken);

        return StatusCode(StatusCodes.Status201Created, ApiResponse.Ok(doc, "Tài liệu đã được tải lên thành công."));
    }
}
