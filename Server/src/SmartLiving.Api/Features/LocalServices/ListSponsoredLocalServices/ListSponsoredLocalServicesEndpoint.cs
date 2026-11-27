using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.LocalServices;

/// <summary>FE-18 Listings of the stations the signed-in owner invited, for the owner to confirm (owner: VinhLT).</summary>
[ApiController]
[Tags("LocalServices")]
[Route("api/v1/local-services")]
[Authorize]
[Authorize(Roles = AppRoles.Owner)]
[Produces("application/json")]
public sealed class ListSponsoredLocalServicesEndpoint(ListSponsoredLocalServicesHandler handler) : ControllerBase
{
    [HttpGet("sponsored")]
    public async Task<IActionResult> Handle(CancellationToken ct) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(User.GetUserId(), ct)));
}
