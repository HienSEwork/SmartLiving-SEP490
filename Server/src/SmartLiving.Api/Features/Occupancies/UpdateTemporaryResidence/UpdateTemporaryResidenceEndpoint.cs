using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Occupancies;

/// <summary>FE-06 Update the temporary-residence registration of a stay (owner: HienNN).</summary>
[ApiController]
[Tags("Occupancies")]
[Route("api/v1/occupancies/{id:guid}/temporary-residence")]
[Authorize(Roles = AppRoles.Owner)]
[Produces("application/json")]
public sealed class UpdateTemporaryResidenceEndpoint(UpdateTemporaryResidenceHandler handler) : ControllerBase
{
    [HttpPut]
    [ProducesResponseType(typeof(ApiResponse<OccupancyResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Handle(Guid id, UpdateTemporaryResidenceRequest request, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(id, request, User.GetUserId(), User.IsInRole(AppRoles.Admin), cancellationToken), "Đã cập nhật thông tin tạm trú."));
}
