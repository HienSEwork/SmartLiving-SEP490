using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Payments;

/// <summary>FE-23 UC-107 View Monthly Amounts Due (owner: AnNCH). Owners see their Mini-Houses, residents their own dues.</summary>
[ApiController]
[Tags("Payments")]
[Route("api/v1/dues")]
[Authorize(Roles = AppRoles.Owner + "," + AppRoles.Resident)]
[Produces("application/json")]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
public sealed class ListDuesEndpoint(ListDuesHandler handler) : ControllerBase
{
    /// <param name="period">Billing period <c>yyyy-MM</c>.</param>
    /// <param name="status">Unpaid, PartiallyPaid, Paid, Overdue or Cancelled.</param>
    /// <param name="miniHouseId">Only dues of this Mini-House.</param>
    /// <param name="cancellationToken">Request cancellation.</param>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<DueResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Handle([FromQuery] string? period, [FromQuery] string? status, [FromQuery] Guid? miniHouseId,
        CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(User.GetActor(), period, status, miniHouseId, cancellationToken)));
}
