using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Administration;

/// <summary>FE-20 List users (owner: HienNN).</summary>
[ApiController]
[Tags("Administration")]
[Route("api/v1/admin/users")]
[Authorize(Roles = AppRoles.Admin)]
[Produces("application/json")]
public sealed class ListUsersEndpoint(ListUsersHandler handler) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<UserAdminResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Handle([FromQuery] ListUsersQuery query, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(query, cancellationToken)));
}
