using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.ServiceReviews;

/// <summary>FE-18 Reported reviews for administrators (owner: VinhLT).</summary>
[ApiController]
[Tags("ServiceReviews")]
[Route("api/v1/service-reviews")]
[Authorize]
[Authorize(Roles = AppRoles.Admin)]
[Produces("application/json")]
public sealed class ListReviewReportsEndpoint(ListReviewReportsHandler handler) : ControllerBase
{
    [HttpGet("reports")]
    public async Task<IActionResult> Handle([FromQuery] string? status, CancellationToken ct) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(status, ct)));
}
