using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.ServiceReviews;

/// <summary>FE-18 The provider replies to a review of its service (owner: VinhLT).</summary>
[ApiController]
[Tags("ServiceReviews")]
[Route("api/v1/service-reviews")]
[Authorize]
[Authorize(Roles = AppRoles.Provider)]
[Produces("application/json")]
public sealed class ReplyToReviewEndpoint(ReplyToReviewHandler handler) : ControllerBase
{
    [HttpPost("{id:guid}/reply")]
    public async Task<IActionResult> Handle(Guid id, ReplyToReviewRequest request, CancellationToken ct) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(User.GetUserId(), id, request, ct)));
}
