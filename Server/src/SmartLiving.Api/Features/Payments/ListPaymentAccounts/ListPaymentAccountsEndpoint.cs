using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Payments;

/// <summary>FE-23 (owner: AnNCH): the bank account each of the owner's Mini-Houses receives transfers on.</summary>
[ApiController]
[Tags("Payments")]
[Route("api/v1/payments/accounts")]
[Authorize(Roles = AppRoles.Owner)]
[Produces("application/json")]
public sealed class ListPaymentAccountsEndpoint(ListPaymentAccountsHandler handler) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<PaymentAccountResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Handle(CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(User.GetActor(), cancellationToken)));
}
