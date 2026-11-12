using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Ai;

[ApiController]
[Tags("Ai")]
[Route("api/v1/ai/anomalies")]
[Authorize(Roles = AppRoles.Owner + "," + AppRoles.Resident)]
[Produces("application/json")]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
public sealed class ViewAnomalyAlertsEndpoint(ViewAnomalyAlertsHandler handler) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<AiAnomalyAlertResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Handle([FromQuery] string? utilityType, [FromQuery] string? severity, [FromQuery] string? status,
        CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(User.GetActor(), new AnomalyAlertFilter(utilityType, severity, status), cancellationToken)));
}
