using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Administration;

/// <summary>FE-20 Lock user account (owner: HienNN).</summary>
[ApiController]
[Tags("Administration")]
[Route("api/v1/admin/users/{id:guid}/lock")]
[Authorize(Roles = AppRoles.Admin)]
[Produces("application/json")]
public sealed class LockUserEndpoint(LockUserHandler handler) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<UserAdminResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Handle(Guid id, LockUserRequest request, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(id, request, User.GetUserId(), cancellationToken), "Đã khoá tài khoản."));
}
