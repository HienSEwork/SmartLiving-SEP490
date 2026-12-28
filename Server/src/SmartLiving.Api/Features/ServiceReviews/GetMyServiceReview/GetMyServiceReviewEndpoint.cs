using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.ServiceReviews;

/// <summary>FE-18 A resident's own review of a service, to fill the edit form (owner: VinhLT).</summary>
[ApiController]
[Tags("ServiceReviews")]
[Route("api/v1/local-services")]
[Authorize]
[Authorize(Roles = AppRoles.Resident)]
[Produces("application/json")]
public sealed class GetMyServiceReviewEndpoint(GetMyServiceReviewHandler handler) : ControllerBase
{
    [HttpGet("{id:guid}/reviews/mine")]
    public async Task<IActionResult> Handle(Guid id, CancellationToken ct) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(User.GetUserId(), id, ct)));
}
