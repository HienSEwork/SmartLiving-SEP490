using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.MiniHouses;

public sealed record UploadDocumentRequest(string? Kind, string? FileUrl);

/// <summary>FE-03 Attach a verification document to a Mini-House by URL (owner: HienNN).</summary>
[ApiController]
[Tags("MiniHouses")]
[Route("api/v1/minihouses/{id:guid}/documents/json")]
[Authorize(Roles = AppRoles.OwnerOrAdmin)]
[Produces("application/json")]
public sealed class UploadMiniHouseDocumentLinkEndpoint(UploadMiniHouseDocumentHandler handler) : ControllerBase
{
    [HttpPost]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(ApiResponse<MiniHouseDocumentResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Handle(
        Guid id,
        [FromBody] UploadDocumentRequest request,
        CancellationToken cancellationToken)
    {
        var doc = await handler.HandleAsync(
            id,
            request.Kind,
            request.FileUrl,
            null,
            User.GetUserId(),
            User.IsInRole(AppRoles.Admin),
            cancellationToken);

        return StatusCode(StatusCodes.Status201Created, ApiResponse.Ok(doc, "Tài liệu đã được thêm thành công."));
    }
}
