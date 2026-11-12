using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Utilities;

[ApiController]
[Tags("Utilities")]
[Route("api/v1/utility/readings")]
[Authorize(Roles = AppRoles.Owner)]
[Produces("application/json")]
public sealed class RecordWaterMeterReadingEndpoint(RecordWaterMeterReadingHandler handler) : ControllerBase
{
    [HttpPost("water")]
    [ProducesResponseType(typeof(ApiResponse<MeterReadingResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Handle(WaterReadingRequest request, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(request, User.GetUserId(), cancellationToken)));
}
