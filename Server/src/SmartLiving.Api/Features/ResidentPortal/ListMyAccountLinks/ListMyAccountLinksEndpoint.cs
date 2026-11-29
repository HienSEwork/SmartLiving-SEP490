using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.ResidentPortal;

/// <summary>Resident portal: owners' requests to link my account waiting for my answer, and the links I accepted.</summary>
[ApiController]
[Tags("Resident portal")]
[Route("api/v1/me/account-links")]
[Authorize(Roles = AppRoles.Resident)]
[Produces("application/json")]
public sealed class ListMyAccountLinksEndpoint(ListMyAccountLinksHandler handler) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<MyAccountLinkResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Handle(CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(User.GetUserId(), cancellationToken)));
}
