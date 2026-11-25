using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.MiniHouses;

/// <summary>FE-03 / UC-95: the uploaded verification file of a Mini-House, for its owner and administrators (private file).</summary>
[ApiController]
[Tags("MiniHouses")]
[Route("api/v1/minihouses/{id:guid}/documents/{documentId:guid}/file")]
[Authorize(Roles = AppRoles.OwnerOrAdmin)]
public sealed class GetMiniHouseDocumentFileEndpoint(GetMiniHouseDocumentFileHandler handler) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(FileStreamResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Handle(Guid id, Guid documentId, CancellationToken cancellationToken)
    {
        var file = await handler.HandleAsync(id, documentId, User.GetUserId(), User.IsInRole(AppRoles.Admin), cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }
}
