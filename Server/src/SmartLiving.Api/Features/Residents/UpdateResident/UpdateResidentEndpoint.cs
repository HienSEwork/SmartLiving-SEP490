using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Residents;

/// <summary>FE-05 Update resident (owner: LocTT, done by HienNN).</summary>
[ApiController]
[Tags("Residents")]
[Route("api/v1/residents")]
[Authorize(Roles = AppRoles.Owner)]
[Produces("application/json")]
public sealed class UpdateResidentEndpoint(UpdateResidentHandler handler) : ControllerBase
{
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<ResidentResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Handle(Guid id, SaveResidentRequest request, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(id, request, User.GetUserId(), cancellationToken), "Đã cập nhật cư dân."));
}
