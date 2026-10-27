using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Contracts;

/// <summary>FE-22 List contracts (owner: HienNN).</summary>
[ApiController]
[Tags("Contracts")]
[Route("api/v1/contracts")]
[Authorize(Roles = AppRoles.Owner)]
[Produces("application/json")]
public sealed class ListContractsEndpoint(ListContractsHandler handler) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<ContractResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Handle([FromQuery] ListContractsQuery query, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(query, User.GetUserId(), cancellationToken)));
}
