using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Payments;

/// <summary>FE-23 UC-109 Confirm a pending payment (owner: AnNCH). Only the managing owner can confirm (BR-48).</summary>
[ApiController]
[Tags("Payments")]
[Route("api/v1/payments")]
[Authorize(Roles = AppRoles.Owner)]
[Produces("application/json")]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
public sealed class ConfirmPaymentEndpoint(ConfirmPaymentHandler handler) : ControllerBase
{
    [HttpPost("{id:guid}/confirm")]
    [ProducesResponseType(typeof(ApiResponse<DueDetailResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Handle(Guid id, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(User.GetActor(), id, cancellationToken), "The payment has been confirmed."));
}
