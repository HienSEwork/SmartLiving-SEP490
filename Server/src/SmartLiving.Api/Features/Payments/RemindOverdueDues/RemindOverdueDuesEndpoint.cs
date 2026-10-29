using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Payments;

/// <summary>FE-23 UC-109 follow-up (owner: AnNCH): one click reminds every resident with an overdue due.</summary>
[ApiController]
[Tags("Payments")]
[Route("api/v1/dues")]
[Authorize(Roles = AppRoles.Owner)]
[Produces("application/json")]
public sealed class RemindOverdueDuesEndpoint(RemindOverdueDuesHandler handler) : ControllerBase
{
    [HttpPost("remind-overdue")]
    [ProducesResponseType(typeof(ApiResponse<RemindDuesResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Handle(CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(User.GetActor(), cancellationToken);
        return Ok(ApiResponse.Ok(result, $"{result.RemindedCount} resident(s) reminded."));
    }
}
