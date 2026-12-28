using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;

namespace SmartLiving.Api.Features.ServiceProviders;

/// <summary>FE-17 One business photo (owner: VinhLT).</summary>
[ApiController]
[Tags("ServiceProviders")]
[Route("api/v1/providers")]
[Authorize]
public sealed class GetProviderPhotoEndpoint(GetProviderPhotoHandler handler) : ControllerBase
{
    [HttpGet("photos/{id:guid}")]
    public async Task<IActionResult> Handle(Guid id, CancellationToken ct)
    {
        var actor = User.GetActor();
        var file = await handler.HandleAsync(actor.UserId, actor.Role, id, ct);
        return File(file.Content, file.ContentType);
    }
}
