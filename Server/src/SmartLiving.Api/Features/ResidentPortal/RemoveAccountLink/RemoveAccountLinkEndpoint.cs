using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.ResidentPortal;

/// <summary>Resident portal: remove a link I accepted earlier; the tenancy itself stays with the owner.</summary>
[ApiController]
[Tags("Resident portal")]
[Route("api/v1/me/account-links")]
[Authorize(Roles = AppRoles.Resident)]
[Produces("application/json")]
public sealed class RemoveAccountLinkEndpoint(RemoveAccountLinkHandler handler) : ControllerBase
{
    [HttpDelete("{residentId:guid}")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Handle(Guid residentId, CancellationToken cancellationToken)
    {
        await handler.HandleAsync(residentId, User.GetUserId(), cancellationToken);
        return Ok(ApiResponse.Ok<object?>(null, "Đã gỡ liên kết tài khoản."));
    }
}
