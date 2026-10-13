using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Profiles;

/// <summary>FE-02 Identity documents of the signed-in resident (owner: AnNCH).</summary>
[ApiController]
[Tags("Profiles")]
[Route("api/v1/profile")]
[Authorize]
[Authorize(Roles = AppRoles.Resident)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[Produces("application/json")]
public sealed class ListIdentityDocumentsEndpoint(ListIdentityDocumentsHandler handler) : ControllerBase
{
    [HttpGet("identity-documents")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<IdentityDocumentResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Handle(CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(User.GetUserId(), cancellationToken)));
}
