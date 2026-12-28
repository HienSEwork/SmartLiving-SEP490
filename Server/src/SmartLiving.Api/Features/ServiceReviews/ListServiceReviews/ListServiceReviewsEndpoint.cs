using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;

namespace SmartLiving.Api.Features.ServiceReviews;

/// <summary>FE-18 Visible reviews of a service for any signed-in user (owner: VinhLT).</summary>
[ApiController]
[Tags("ServiceReviews")]
[Route("api/v1/local-services")]
[Authorize]
[Produces("application/json")]
public sealed class ListServiceReviewsEndpoint(ListServiceReviewsHandler handler) : ControllerBase
{
    [HttpGet("{id:guid}/reviews")]
    public async Task<IActionResult> Handle(Guid id, CancellationToken ct) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(id, ct)));
}
