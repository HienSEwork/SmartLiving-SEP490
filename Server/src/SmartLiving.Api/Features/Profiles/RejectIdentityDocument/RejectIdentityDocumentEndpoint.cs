using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Profiles;

/// <summary>FE-02 (owner: AnNCH): the owner refuses a resident's new ID card with a reason.</summary>
[ApiController]
[Tags("Profiles")]
[Route("api/v1/identity-reviews")]
[Authorize(Roles = AppRoles.Owner)]
[Produces("application/json")]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
public sealed class RejectIdentityDocumentEndpoint(RejectIdentityDocumentHandler handler) : ControllerBase
{
    [HttpPost("{id:guid}/reject")]
    [ProducesResponseType(typeof(ApiResponse<IdentityDocumentResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Handle(Guid id, RejectIdentityDocumentRequest request, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(User.GetUserId(), id, request, cancellationToken), "Đã từ chối CCCD của cư dân."));
}
