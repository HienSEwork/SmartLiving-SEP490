using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.LocalServices;

/// <summary>FE-18 Services of the signed-in provider (owner: VinhLT).</summary>
[ApiController]
[Tags("LocalServices")]
[Route("api/v1/local-services")]
[Authorize]
[Authorize(Roles = AppRoles.Provider)]
[Produces("application/json")]
public sealed class ListMyLocalServicesEndpoint(ListMyLocalServicesHandler handler) : ControllerBase
{
    [HttpGet("me")]
    public async Task<IActionResult> Handle(CancellationToken ct) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(User.GetUserId(), ct)));
}
