using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Administration;

/// <summary>FE-20 Get user by id (owner: HienNN).</summary>
[ApiController]
[Tags("Administration")]
[Route("api/v1/admin/users")]
[Authorize(Roles = AppRoles.Admin)]
[Produces("application/json")]
public sealed class GetUserByIdEndpoint(GetUserByIdHandler handler) : ControllerBase
{
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<UserAdminResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Handle(Guid id, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(id, cancellationToken)));
}
