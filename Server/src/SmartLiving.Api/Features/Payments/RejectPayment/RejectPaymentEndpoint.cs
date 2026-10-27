using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Payments;

/// <summary>FE-23 UC-109 Reject a pending payment (owner: AnNCH). The due is not changed.</summary>
[ApiController]
[Tags("Payments")]
[Route("api/v1/payments")]
[Authorize(Roles = AppRoles.Owner)]
[Produces("application/json")]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
public sealed class RejectPaymentEndpoint(RejectPaymentHandler handler) : ControllerBase
{
    [HttpPost("{id:guid}/reject")]
    [ProducesResponseType(typeof(ApiResponse<DueDetailResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Handle(Guid id, RejectPaymentRequest request, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(User.GetActor(), id, request, cancellationToken), "The payment has been rejected."));
}
