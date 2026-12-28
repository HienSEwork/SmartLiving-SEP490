using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.ServiceReviews;

/// <summary>FE-18 Every review for administrators, any status, with an optional filter (owner: VinhLT).</summary>
[ApiController]
[Tags("ServiceReviews")]
[Route("api/v1/service-reviews")]
[Authorize]
[Authorize(Roles = AppRoles.Admin)]
[Produces("application/json")]
public sealed class ListAllServiceReviewsEndpoint(ListAllServiceReviewsHandler handler) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Handle([FromQuery] string? status, [FromQuery] Guid? serviceId, CancellationToken ct) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(status, serviceId, ct)));
}
