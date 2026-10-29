using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Administration;

/// <summary>FE-20 Unlock user account (owner: HienNN).</summary>
[ApiController]
[Tags("Administration")]
[Route("api/v1/admin/users/{id:guid}/unlock")]
[Authorize(Roles = AppRoles.Admin)]
[Produces("application/json")]
public sealed class UnlockUserEndpoint(UnlockUserHandler handler) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<UserAdminResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Handle(Guid id, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(id, User.GetUserId(), cancellationToken), "Đã mở khoá tài khoản."));
}
