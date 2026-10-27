using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Payments;

/// <summary>FE-23 UC-108 Record Resident Payment (owner: AnNCH). Partial payments are allowed.</summary>
[ApiController]
[Tags("Payments")]
[Route("api/v1/dues")]
[Authorize(Roles = AppRoles.Owner)]
[Produces("application/json")]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
public sealed class RecordPaymentEndpoint(RecordPaymentHandler handler) : ControllerBase
{
    [HttpPost("{id:guid}/payments")]
    [ProducesResponseType(typeof(ApiResponse<DueDetailResponse>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Handle(Guid id, RecordPaymentRequest request, CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(User.GetActor(), id, request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse.Ok(result, "The payment has been recorded."));
    }
}
