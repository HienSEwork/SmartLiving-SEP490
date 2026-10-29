using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Profiles;

/// <summary>FE-02 (owner: AnNCH): file of an identity document of a resident the owner manages, to verify a new ID card.</summary>
[ApiController]
[Tags("Profiles")]
[Route("api/v1/identity-reviews")]
[Authorize(Roles = AppRoles.Owner)]
public sealed class GetIdentityReviewFileEndpoint(GetIdentityReviewFileHandler handler) : ControllerBase
{
    [HttpGet("documents/{id:guid}/file")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Handle(Guid id, CancellationToken cancellationToken)
    {
        var file = await handler.HandleAsync(User.GetUserId(), id, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }
}
