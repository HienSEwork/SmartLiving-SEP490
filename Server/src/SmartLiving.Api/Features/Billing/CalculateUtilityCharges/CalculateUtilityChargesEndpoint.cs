using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Billing;

/// <summary>
/// FE-09 UC-41 Calculate Utility Charges / UC-42 after a room transfer (owner: AnNCH): the charges of each room for a
/// period, or why they cannot be calculated yet.
/// </summary>
[ApiController]
[Tags("Billing")]
[Route("api/v1/invoices")]
[Authorize(Roles = AppRoles.Owner)]
[Produces("application/json")]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
public sealed class CalculateUtilityChargesEndpoint(CalculateUtilityChargesHandler handler) : ControllerBase
{
    [HttpGet("charges")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<RoomChargeResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Handle([FromQuery] string? periodMonth, [FromQuery] Guid? miniHouseId, [FromQuery] Guid? roomId,
        CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(User.GetActor(), periodMonth, miniHouseId, roomId, cancellationToken)));
}
