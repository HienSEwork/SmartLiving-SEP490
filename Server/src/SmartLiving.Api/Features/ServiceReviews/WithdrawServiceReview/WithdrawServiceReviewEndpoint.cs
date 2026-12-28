using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.ServiceReviews;

/// <summary>FE-18 A resident takes back their own review (owner: VinhLT).</summary>
[ApiController]
[Tags("ServiceReviews")]
[Route("api/v1/local-services")]
[Authorize]
[Authorize(Roles = AppRoles.Resident)]
[Produces("application/json")]
public sealed class WithdrawServiceReviewEndpoint(WithdrawServiceReviewHandler handler) : ControllerBase
{
    [HttpDelete("{id:guid}/reviews/mine")]
    public async Task<IActionResult> Handle(Guid id, CancellationToken ct)
    {
        await handler.HandleAsync(User.GetUserId(), id, ct);
        return Ok(ApiResponse.Ok(new WithdrawServiceReviewResponse(true)));
    }
}
