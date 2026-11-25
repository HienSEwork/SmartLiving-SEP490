using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Administration;

/// <summary>FE-20 UC-95 review queue of Mini-House and service provider verification (owner: PhucNV).</summary>
[ApiController]
[Tags("Administration")]
[Route("api/v1/admin/verifications")]
[Authorize(Roles = AppRoles.Admin)]
[Produces("application/json")]
public sealed class ListPendingVerificationsEndpoint(ListPendingVerificationsHandler handler) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PendingVerificationPage>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Handle([FromQuery] ListPendingVerificationsQuery query, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(query, cancellationToken)));
}
