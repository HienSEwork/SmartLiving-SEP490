using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;

namespace SmartLiving.Api.Features.Profiles;

/// <summary>FE-02 Uploaded avatar of the signed-in user (owner: AnNCH).</summary>
[ApiController]
[Tags("Profiles")]
[Route("api/v1/profile")]
[Authorize]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[Produces("application/json")]
public sealed class GetAvatarEndpoint(GetAvatarHandler handler) : ControllerBase
{
    [HttpGet("avatar")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Handle(CancellationToken cancellationToken)
    {
        var file = await handler.HandleAsync(User.GetUserId(), cancellationToken);
        return File(file.Content, file.ContentType);
    }
}
