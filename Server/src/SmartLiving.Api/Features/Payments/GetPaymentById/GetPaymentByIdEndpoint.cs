using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Payments;

/// <summary>FE-23 Get payment by id (owner: PhucNV).</summary>
[ApiController]
[Tags("Payments")]
[Route("api/v1/payments")]
[Authorize(Roles = AppRoles.OwnerOrAdmin)]
[Produces("application/json")]
public sealed class GetPaymentByIdEndpoint(GetPaymentByIdHandler handler) : ControllerBase
{
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<PaymentResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Handle(Guid id, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(id, cancellationToken)));
}
