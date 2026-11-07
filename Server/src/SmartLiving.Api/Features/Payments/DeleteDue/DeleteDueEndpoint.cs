using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Payments;

/// <summary>FE-23 (owner: AnNCH): the owner removes a wrong due that nobody has paid or reported yet, so it can be generated again.</summary>
[ApiController]
[Tags("Payments")]
[Route("api/v1/dues")]
[Authorize(Roles = AppRoles.Owner)]
[Produces("application/json")]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
public sealed class DeleteDueEndpoint(DeleteDueHandler handler) : ControllerBase
{
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Handle(Guid id, DeleteDueRequest request, CancellationToken cancellationToken)
    {
        await handler.HandleAsync(User.GetActor(), id, request, cancellationToken);
        return Ok(ApiResponse.Ok<object?>(null, "Đã xóa khoản thu."));
    }
}
