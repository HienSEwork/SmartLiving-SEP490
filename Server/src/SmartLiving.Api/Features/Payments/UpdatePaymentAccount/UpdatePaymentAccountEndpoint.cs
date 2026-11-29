using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Payments;

/// <summary>FE-23 (owner: AnNCH): the owner sets the bank account of one of their Mini-Houses (BR-05).</summary>
[ApiController]
[Tags("Payments")]
[Route("api/v1/payments/accounts")]
[Authorize(Roles = AppRoles.Owner)]
[Produces("application/json")]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
public sealed class UpdatePaymentAccountEndpoint(UpdatePaymentAccountHandler handler) : ControllerBase
{
    [HttpPut("{miniHouseId:guid}")]
    [ProducesResponseType(typeof(ApiResponse<PaymentAccountResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Handle(Guid miniHouseId, UpdatePaymentAccountRequest request, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(User.GetActor(), miniHouseId, request, cancellationToken), "The receiving account has been saved."));
}
