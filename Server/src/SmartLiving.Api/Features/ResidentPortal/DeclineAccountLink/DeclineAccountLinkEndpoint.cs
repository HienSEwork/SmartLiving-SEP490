using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.ResidentPortal;

/// <summary>Resident portal: refuse an owner's request to link my account.</summary>
[ApiController]
[Tags("Resident portal")]
[Route("api/v1/me/account-links")]
[Authorize(Roles = AppRoles.Resident)]
[Produces("application/json")]
public sealed class DeclineAccountLinkEndpoint(DeclineAccountLinkHandler handler) : ControllerBase
{
    [HttpPost("{residentId:guid}/decline")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Handle(Guid residentId, CancellationToken cancellationToken)
    {
        await handler.HandleAsync(residentId, User.GetUserId(), cancellationToken);
        return Ok(ApiResponse.Ok<object?>(null, "Đã từ chối yêu cầu liên kết."));
    }
}
