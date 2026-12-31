using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Maintenance;

/// <summary>FE-11 UC-53 move the appointment of the current technician; quote and resident consent are kept (owner: PhucNV).</summary>
[ApiController]
[Tags("Maintenance")]
[Route("api/v1/maintenance")]
[Authorize]
[Authorize(Roles = AppRoles.Owner)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
[Produces("application/json")]
public sealed class RescheduleAssignmentEndpoint(RescheduleAssignmentHandler handler) : ControllerBase
{
    [HttpPost("assignments/{id:guid}/reschedule")]
    [ProducesResponseType(typeof(ApiResponse<MaintenanceRequestDetailResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Handle(Guid id, RescheduleAssignmentRequest? request, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(User.GetActor(), id,
            request ?? new RescheduleAssignmentRequest(null), cancellationToken), "The appointment has been moved."));
}
