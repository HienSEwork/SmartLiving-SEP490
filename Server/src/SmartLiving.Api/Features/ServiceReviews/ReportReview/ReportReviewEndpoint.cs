using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.ServiceReviews;

/// <summary>FE-18 The provider reports a review of its service (owner: VinhLT).</summary>
[ApiController]
[Tags("ServiceReviews")]
[Route("api/v1/service-reviews")]
[Authorize]
[Authorize(Roles = AppRoles.Provider)]
[Produces("application/json")]
public sealed class ReportReviewEndpoint(ReportReviewHandler handler) : ControllerBase
{
    [HttpPost("{id:guid}/report")]
    public async Task<IActionResult> Handle(Guid id, ReportReviewRequest request, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, ApiResponse.Ok(await handler.HandleAsync(User.GetUserId(), id, request, ct)));
}
