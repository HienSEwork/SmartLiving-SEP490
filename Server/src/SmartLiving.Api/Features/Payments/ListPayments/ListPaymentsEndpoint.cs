using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Payments;

/// <summary>FE-23 UC-110 View Payment History (owner: AnNCH). Owners see their Mini-Houses, residents their own payments.</summary>
[ApiController]
[Tags("Payments")]
[Route("api/v1/payments")]
[Authorize(Roles = AppRoles.Owner + "," + AppRoles.Resident)]
[Produces("application/json")]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
public sealed class ListPaymentsEndpoint(ListPaymentsHandler handler) : ControllerBase
{
    /// <param name="period">Billing period <c>yyyy-MM</c>.</param>
    /// <param name="status">Pending, Confirmed or Rejected.</param>
    /// <param name="miniHouseId">Only payments of this Mini-House.</param>
    /// <param name="dueId">Only payments of this monthly due.</param>
    /// <param name="cancellationToken">Request cancellation.</param>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<PaymentResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Handle([FromQuery] string? period, [FromQuery] string? status, [FromQuery] Guid? miniHouseId,
        [FromQuery] Guid? dueId, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(User.GetActor(), period, status, miniHouseId, dueId, cancellationToken)));
}
