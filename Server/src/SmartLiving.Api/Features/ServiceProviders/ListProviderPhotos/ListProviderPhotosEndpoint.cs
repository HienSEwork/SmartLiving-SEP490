using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;

namespace SmartLiving.Api.Features.ServiceProviders;

/// <summary>FE-17 Photos of a business profile: public once approved, otherwise for the provider and administrators (owner: VinhLT).</summary>
[ApiController]
[Tags("ServiceProviders")]
[Route("api/v1/providers")]
[Authorize]
[Produces("application/json")]
public sealed class ListProviderPhotosEndpoint(ListProviderPhotosHandler handler) : ControllerBase
{
    [HttpGet("{id:guid}/photos")]
    public async Task<IActionResult> Handle(Guid id, CancellationToken ct)
    {
        var actor = User.GetActor();
        return Ok(ApiResponse.Ok(await handler.HandleAsync(actor.UserId, actor.Role, id, ct)));
    }
}
