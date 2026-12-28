using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.ServiceReviews;

/// <summary>FE-18 A resident rates a service they contacted (owner: VinhLT).</summary>
[ApiController]
[Tags("ServiceReviews")]
[Route("api/v1/local-services")]
[Authorize]
[Authorize(Roles = AppRoles.Resident)]
[Produces("application/json")]
public sealed class SubmitServiceReviewEndpoint(SubmitServiceReviewHandler handler) : ControllerBase
{
    [HttpPost("{id:guid}/reviews")]
    public async Task<IActionResult> Handle(Guid id, SubmitServiceReviewRequest request, CancellationToken ct) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(User.GetUserId(), id, request, ct)));
}
