using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.ResidentPortal;

/// <summary>Resident portal: accept an owner's request to link my account to their resident record.</summary>
[ApiController]
[Tags("Resident portal")]
[Route("api/v1/me/account-links")]
[Authorize(Roles = AppRoles.Resident)]
[Produces("application/json")]
public sealed class AcceptAccountLinkEndpoint(AcceptAccountLinkHandler handler) : ControllerBase
{
    [HttpPost("{residentId:guid}/accept")]
    [ProducesResponseType(typeof(ApiResponse<MyAccountLinkResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Handle(Guid residentId, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(residentId, User.GetUserId(), cancellationToken), "Đã liên kết tài khoản."));
}
