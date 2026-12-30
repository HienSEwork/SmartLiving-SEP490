using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;

namespace SmartLiving.Api.Features.LocalServices;

/// <summary>FE-18 Photos of a service, in order (owner: VinhLT).</summary>
[ApiController]
[Tags("LocalServices")]
[Route("api/v1/local-services")]
[Authorize]
[Produces("application/json")]
public sealed class ListServicePhotosEndpoint(ListServicePhotosHandler handler) : ControllerBase
{
    [HttpGet("{id:guid}/photos")]
    public async Task<IActionResult> Handle(Guid id, CancellationToken ct)
    {
        var actor = User.GetActor();
        return Ok(ApiResponse.Ok(await handler.HandleAsync(actor.UserId, actor.Role, id, ct)));
    }
}
