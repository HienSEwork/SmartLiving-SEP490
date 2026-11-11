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
public sealed class UpdateElectricityReadingEndpoint(UpdateElectricityReadingHandler handler) : ControllerBase
{
    [HttpPut("electricity/{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<MeterReadingResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Handle(Guid id, ElectricityReadingRequest request, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(id, request, User.GetUserId(), cancellationToken)));
}
