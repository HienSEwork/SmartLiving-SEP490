using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Payments;

/// <summary>FE-23 extension (owner: AnNCH): the resident withdraws a payment report the owner has not handled yet.</summary>
[ApiController]
[Tags("Payments")]
[Route("api/v1/payments")]
[Authorize(Roles = AppRoles.Resident)]
[Produces("application/json")]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
public sealed class CancelPaymentReportEndpoint(CancelPaymentReportHandler handler) : ControllerBase
{
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<DueDetailResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Handle(Guid id, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(User.GetActor(), id, cancellationToken), "Your payment report has been withdrawn."));
}
