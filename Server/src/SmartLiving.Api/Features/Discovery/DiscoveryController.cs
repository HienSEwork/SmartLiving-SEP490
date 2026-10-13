using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;

namespace SmartLiving.Api.Features.Discovery;

/// <summary>FE-15 Nearby Service / FE-16 Location &amp; Map (owner: VinhLT).</summary>
[ApiController]
[Route("api/v1/discovery/nearby")]
[Authorize]
[Produces("application/json")]
public sealed class DiscoveryController(IDiscoveryService discoveryService) : ControllerBase
{
    /// <summary>Places around <c>latitude</c>/<c>longitude</c> within <c>radiusMeters</c> (max 5000).</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<NearbyResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Search([FromQuery] NearbySearchRequest request, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await discoveryService.SearchNearbyAsync(request, cancellationToken)));
}
