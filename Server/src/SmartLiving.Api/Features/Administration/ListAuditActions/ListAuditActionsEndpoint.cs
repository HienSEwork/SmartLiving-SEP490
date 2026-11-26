using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Administration;

/// <summary>FE-20 UC-96 action codes available as audit log filters (owner: PhucNV).</summary>
[ApiController]
[Tags("Administration")]
[Route("api/v1/admin/audit-logs/actions")]
[Authorize(Roles = AppRoles.Admin)]
[Produces("application/json")]
public sealed class ListAuditActionsEndpoint(ListAuditActionsHandler handler) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<AuditActionResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Handle(CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(cancellationToken)));
}
