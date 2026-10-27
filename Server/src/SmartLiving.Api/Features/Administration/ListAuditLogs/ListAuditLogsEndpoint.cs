using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Administration;

/// <summary>FE-20 View audit logs (owner: HienNN).</summary>
[ApiController]
[Tags("Administration")]
[Route("api/v1/admin/audit-logs")]
[Authorize(Roles = AppRoles.Admin)]
[Produces("application/json")]
public sealed class ListAuditLogsEndpoint(ListAuditLogsHandler handler) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<AuditLogPage>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Handle([FromQuery] ListAuditLogsQuery query, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(query, cancellationToken)));
}
