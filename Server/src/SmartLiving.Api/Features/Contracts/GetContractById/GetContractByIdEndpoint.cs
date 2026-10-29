using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Contracts;

/// <summary>FE-22 Get contract by id (owner: HienNN).</summary>
[ApiController]
[Tags("Contracts")]
[Route("api/v1/contracts")]
[Authorize(Roles = AppRoles.Owner)]
[Produces("application/json")]
public sealed class GetContractByIdEndpoint(GetContractByIdHandler handler) : ControllerBase
{
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<ContractResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Handle(Guid id, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(id, User.GetUserId(), cancellationToken)));
}
