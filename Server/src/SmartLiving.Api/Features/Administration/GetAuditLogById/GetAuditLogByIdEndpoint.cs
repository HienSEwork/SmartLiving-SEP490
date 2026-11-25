using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Administration;

/// <summary>FE-20 UC-96 one audit log entry (owner: PhucNV).</summary>
[ApiController]
[Tags("Administration")]
[Route("api/v1/admin/audit-logs/{id:guid}")]
[Authorize(Roles = AppRoles.Admin)]
[Produces("application/json")]
public sealed class GetAuditLogByIdEndpoint(GetAuditLogByIdHandler handler) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<AuditLogDetailResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Handle(Guid id, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(id, cancellationToken)));
}
