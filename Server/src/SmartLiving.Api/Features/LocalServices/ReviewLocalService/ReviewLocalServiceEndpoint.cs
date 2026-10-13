using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.LocalServices;

/// <summary>FE-18 Review Local Service Listing: approve or reject with a reason (owner: VinhLT).</summary>
[ApiController]
[Tags("LocalServices")]
[Route("api/v1/local-services")]
[Authorize]
[Authorize(Roles = AppRoles.Admin)]
[Produces("application/json")]
public sealed class ReviewLocalServiceEndpoint(ReviewLocalServiceHandler handler) : ControllerBase
{
    [HttpPost("{id:guid}/review")]
    public async Task<IActionResult> Handle(Guid id, ReviewLocalServiceRequest request, CancellationToken ct) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(id, User.GetUserId(), request, ct)));
}
