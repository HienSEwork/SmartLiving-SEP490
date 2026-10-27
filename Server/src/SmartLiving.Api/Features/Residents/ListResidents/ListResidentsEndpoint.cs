using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Residents;

/// <summary>FE-05 List residents (owner: LocTT, done by HienNN).</summary>
[ApiController]
[Tags("Residents")]
[Route("api/v1/residents")]
[Authorize(Roles = AppRoles.Owner)]
[Produces("application/json")]
public sealed class ListResidentsEndpoint(ListResidentsHandler handler) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<ResidentResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Handle([FromQuery] ListResidentsQuery query, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(query, User.GetUserId(), cancellationToken)));
}
