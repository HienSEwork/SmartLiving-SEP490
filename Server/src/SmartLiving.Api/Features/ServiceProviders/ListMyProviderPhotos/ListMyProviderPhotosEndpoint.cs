using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.ServiceProviders;

/// <summary>FE-17 The provider's own business photos (owner: VinhLT).</summary>
[ApiController]
[Tags("ServiceProviders")]
[Route("api/v1/providers")]
[Authorize]
[Authorize(Roles = AppRoles.Provider)]
[Produces("application/json")]
public sealed class ListMyProviderPhotosEndpoint(ListProviderPhotosHandler handler) : ControllerBase
{
    [HttpGet("me/photos")]
    public async Task<IActionResult> Handle(CancellationToken ct) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(User.GetUserId(), AppRoles.Provider, null, ct)));
}
