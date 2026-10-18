using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Discovery;

/// <summary>UC-73/74: fresh published listing details and the approved provider's public contact.</summary>
[ApiController]
[Tags("Discovery")]
[Route("api/v1/discovery/services/{id:guid}")]
[Authorize(Roles = AppRoles.Resident + "," + AppRoles.Owner + "," + AppRoles.Admin)]
[Produces("application/json")]
public sealed class GetDiscoveryServiceEndpoint(GetDiscoveryServiceHandler handler) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<DiscoveryServiceResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Handle(Guid id, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(id, cancellationToken)));
}
