using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Utilities;

/// <summary>FE-07/FE-08 List meter readings (owner: PhucNV).</summary>
[ApiController]
[Tags("Utilities")]
[Route("api/v1/utility/readings")]
[Authorize(Roles = AppRoles.Owner)]
[Produces("application/json")]
public sealed class ListMeterReadingsEndpoint(ListMeterReadingsHandler handler) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<MeterReadingResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Handle([FromQuery] Guid? roomId, [FromQuery] string? periodMonth, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(User.GetUserId(), roomId, periodMonth, cancellationToken)));
}
