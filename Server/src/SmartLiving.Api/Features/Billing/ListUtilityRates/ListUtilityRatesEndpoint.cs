using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Billing;

/// <summary>FE-09 UC-39 / UC-40: electricity and water rates of the owner's Mini-Houses (owner: AnNCH).</summary>
[ApiController]
[Tags("Billing")]
[Route("api/v1/tariffs")]
[Authorize(Roles = AppRoles.Owner)]
[Produces("application/json")]
public sealed class ListUtilityRatesEndpoint(ListUtilityRatesHandler handler) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<UtilityRateResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Handle(CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(User.GetActor(), cancellationToken)));
}
