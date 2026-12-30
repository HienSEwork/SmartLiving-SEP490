using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Maintenance;

/// <summary>FE-12 The signed-in technician is free again at a time they had blocked (owner: PhucNV).</summary>
[ApiController]
[Tags("Maintenance Tasks")]
[Route("api/v1/maintenance/technicians/me/busy-times")]
[Authorize(Roles = AppRoles.Technician)]
[Produces("application/json")]
public sealed class RemoveMyBusyTimeEndpoint(RemoveMyBusyTimeHandler handler) : ControllerBase
{
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Handle(Guid id, CancellationToken cancellationToken)
    {
        await handler.HandleAsync(User.GetActor(), id, cancellationToken);
        return Ok(ApiResponse.Ok<object?>(null, "Đã xoá lịch bận."));
    }
}
