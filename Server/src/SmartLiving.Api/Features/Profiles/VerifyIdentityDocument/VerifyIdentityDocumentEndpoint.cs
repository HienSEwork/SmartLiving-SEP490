using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Profiles;

/// <summary>FE-02 (owner: AnNCH): the owner confirms a resident's new ID card.</summary>
[ApiController]
[Tags("Profiles")]
[Route("api/v1/identity-reviews")]
[Authorize(Roles = AppRoles.Owner)]
[Produces("application/json")]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
public sealed class VerifyIdentityDocumentEndpoint(VerifyIdentityDocumentHandler handler) : ControllerBase
{
    [HttpPost("{id:guid}/verify")]
    [ProducesResponseType(typeof(ApiResponse<IdentityDocumentResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Handle(Guid id, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(User.GetUserId(), id, cancellationToken), "Đã xác minh CCCD của cư dân."));
}
