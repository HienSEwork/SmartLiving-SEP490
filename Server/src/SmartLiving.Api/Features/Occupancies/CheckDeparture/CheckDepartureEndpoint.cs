using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Occupancies;

/// <summary>FE-06 What to settle before a resident leaves the room (owner: HienNN).</summary>
[ApiController]
[Tags("Occupancies")]
[Route("api/v1/occupancies/{id:guid}/departure")]
[Authorize(Roles = AppRoles.Owner)]
[Produces("application/json")]
public sealed class CheckDepartureEndpoint(CheckDepartureHandler handler) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<DepartureResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Handle(Guid id, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(id, User.GetUserId(), User.IsInRole(AppRoles.Admin), cancellationToken)));
}
