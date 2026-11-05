using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Utilities;

/// <summary>FE-07/FE-08 Get meter reading by id (owner: PhucNV).</summary>
[ApiController]
[Tags("Utilities")]
[Route("api/v1/utility/readings")]
[Authorize(Roles = AppRoles.Owner)]
[Produces("application/json")]
public sealed class GetMeterReadingByIdEndpoint(GetMeterReadingByIdHandler handler) : ControllerBase
{
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<MeterReadingResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Handle(Guid id, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(id, User.GetUserId(), cancellationToken)));
}
