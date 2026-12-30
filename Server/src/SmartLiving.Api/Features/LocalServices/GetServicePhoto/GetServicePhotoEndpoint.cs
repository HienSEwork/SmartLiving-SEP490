using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;

namespace SmartLiving.Api.Features.LocalServices;

/// <summary>FE-18 One photo of a service (owner: VinhLT).</summary>
[ApiController]
[Tags("LocalServices")]
[Route("api/v1/local-services")]
[Authorize]
public sealed class GetServicePhotoEndpoint(GetServicePhotoHandler handler) : ControllerBase
{
    [HttpGet("photos/{id:guid}")]
    public async Task<IActionResult> Handle(Guid id, CancellationToken ct)
    {
        var actor = User.GetActor();
        var file = await handler.HandleAsync(actor.UserId, actor.Role, id, ct);
        return File(file.Content, file.ContentType);
    }
}
