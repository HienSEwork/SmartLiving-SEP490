using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;

namespace SmartLiving.Api.Features.ServiceReviews;

/// <summary>FE-18 Photo of a review for any signed-in user (owner: VinhLT).</summary>
[ApiController]
[Tags("ServiceReviews")]
[Route("api/v1/service-reviews")]
[Authorize]
public sealed class GetReviewImageEndpoint(GetReviewImageHandler handler) : ControllerBase
{
    [HttpGet("images/{id:guid}")]
    public async Task<IActionResult> Handle(Guid id, CancellationToken ct)
    {
        var actor = User.GetActor();
        var file = await handler.HandleAsync(actor.UserId, actor.Role, id, ct);
        return File(file.Content, file.ContentType);
    }
}
