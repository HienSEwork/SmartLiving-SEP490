using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Profiles;

/// <summary>FE-02 File of one of the signed-in resident's identity documents (BR-09: owner only) (owner: AnNCH).</summary>
[ApiController]
[Tags("Profiles")]
[Route("api/v1/profile")]
[Authorize]
[Authorize(Roles = AppRoles.Resident)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[Produces("application/json")]
public sealed class GetIdentityDocumentFileEndpoint(GetIdentityDocumentFileHandler handler) : ControllerBase
{
    [HttpGet("identity-documents/{id:guid}/file")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Handle(Guid id, CancellationToken cancellationToken)
    {
        var file = await handler.HandleAsync(User.GetUserId(), id, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }
}
