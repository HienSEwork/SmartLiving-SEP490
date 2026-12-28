using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.ServiceReviews;

/// <summary>FE-18 Reviews of the provider's own service that an administrator hid, with the reason (owner: VinhLT).</summary>
[ApiController]
[Tags("ServiceReviews")]
[Route("api/v1/local-services")]
[Authorize]
[Authorize(Roles = AppRoles.Provider)]
[Produces("application/json")]
public sealed class ListHiddenReviewsEndpoint(ListHiddenReviewsHandler handler) : ControllerBase
{
    [HttpGet("{id:guid}/reviews/hidden")]
    public async Task<IActionResult> Handle(Guid id, CancellationToken ct) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(User.GetUserId(), id, ct)));
}
