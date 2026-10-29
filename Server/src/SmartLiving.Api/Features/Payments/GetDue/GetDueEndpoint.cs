using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Payments;

/// <summary>FE-23 UC-107 details of one monthly due with its payments (owner: AnNCH).</summary>
[ApiController]
[Tags("Payments")]
[Route("api/v1/dues")]
[Authorize(Roles = AppRoles.Owner + "," + AppRoles.Resident)]
[Produces("application/json")]
public sealed class GetDueEndpoint(GetDueHandler handler) : ControllerBase
{
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<DueDetailResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Handle(Guid id, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(User.GetActor(), id, cancellationToken)));
}
