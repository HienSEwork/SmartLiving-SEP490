using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.ServiceReviews;

/// <summary>FE-18 An administrator decides a reported review (owner: VinhLT).</summary>
[ApiController]
[Tags("ServiceReviews")]
[Route("api/v1/service-reviews")]
[Authorize]
[Authorize(Roles = AppRoles.Admin)]
[Produces("application/json")]
public sealed class ResolveReviewReportEndpoint(ResolveReviewReportHandler handler) : ControllerBase
{
    [HttpPost("reports/{id:guid}/resolve")]
    public async Task<IActionResult> Handle(Guid id, ResolveReviewReportRequest request, CancellationToken ct) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(User.GetUserId(), id, request, ct)));
}
