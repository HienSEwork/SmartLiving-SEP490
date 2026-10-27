using SmartLiving.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;

namespace SmartLiving.Api.Features.Discovery;

/// <summary>FE-15 Nearby Service / FE-16 Location &amp; Map: search places around a point (owner: VinhLT).</summary>
[ApiController]
[Tags("Discovery")]
[Route("api/v1/discovery/nearby")]
[Authorize(Roles = AppRoles.Resident)]
[Produces("application/json")]
public sealed class SearchNearbyEndpoint(SearchNearbyHandler handler) : ControllerBase
{
    /// <summary>Places around <c>latitude</c>/<c>longitude</c> within <c>radiusMeters</c> (max 5000).</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<NearbyResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Handle([FromQuery] NearbySearchRequest request, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(request, cancellationToken)));
}
