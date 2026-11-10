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
public sealed class RecordElectricityReadingEndpoint(RecordElectricityReadingHandler handler) : ControllerBase
{
    [HttpPost("electricity")]
    [ProducesResponseType(typeof(ApiResponse<MeterReadingResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Handle(ElectricityReadingRequest request, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(request, User.GetUserId(), cancellationToken)));
}
