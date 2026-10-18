using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Discovery;

/// <summary>FE-15: search published SmartLiving services around a selected point (owner: VinhLT).</summary>
[ApiController]
[Tags("Discovery")]
[Route("api/v1/discovery/nearby")]
[Authorize(Roles = AppRoles.Resident + "," + AppRoles.Owner + "," + AppRoles.Admin)]
[Produces("application/json")]
public sealed class SearchNearbyEndpoint(SearchNearbyHandler handler) : ControllerBase
{
    /// <summary>Published local services around coordinates; radii 500/1000/2000/5000 m, optional keyword and category.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<DiscoveryServiceResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Handle([FromQuery] NearbySearchRequest request, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(request, cancellationToken)));
}
