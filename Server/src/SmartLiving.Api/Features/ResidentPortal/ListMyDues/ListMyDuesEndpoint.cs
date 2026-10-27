using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.ResidentPortal;

/// <summary>Resident portal: my monthly amounts due and payment history.</summary>
[ApiController]
[Tags("Resident portal")]
[Route("api/v1/me/dues")]
[Authorize(Roles = AppRoles.Resident)]
[Produces("application/json")]
public sealed class ListMyDuesEndpoint(ListMyDuesHandler handler) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<MyDueResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Handle(CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(User.GetUserId(), cancellationToken)));
}
