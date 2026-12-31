using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Maintenance;

/// <summary>
/// FE-11 BR-38 Owner answers a resident who disagreed with their part of a quote (revise the split once, or go ahead), or goes
/// ahead when the resident did not answer in time (owner: PhucNV).
/// </summary>
[ApiController]
[Tags("Maintenance")]
[Route("api/v1/maintenance/quotes")]
[Authorize(Roles = AppRoles.Owner)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
[Produces("application/json")]
public sealed class ResolveQuoteShareEndpoint(ResolveQuoteShareHandler handler) : ControllerBase
{
    [HttpPost("{id:guid}/cost-share")]
    [ProducesResponseType(typeof(ApiResponse<MaintenanceRequestDetailResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Handle(Guid id, ResolveQuoteShareRequest request, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(User.GetActor(), id, request, cancellationToken), "The cost share has been updated."));
}
