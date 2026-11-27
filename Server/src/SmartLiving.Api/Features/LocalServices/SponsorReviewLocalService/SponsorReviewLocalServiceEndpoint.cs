using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.LocalServices;

/// <summary>FE-18 The owner who invited a station confirms or declines one of its listings (owner: VinhLT).</summary>
[ApiController]
[Tags("LocalServices")]
[Route("api/v1/local-services")]
[Authorize]
[Authorize(Roles = AppRoles.Owner)]
[Produces("application/json")]
public sealed class SponsorReviewLocalServiceEndpoint(SponsorReviewLocalServiceHandler handler) : ControllerBase
{
    [HttpPost("{id:guid}/sponsor-review")]
    public async Task<IActionResult> Handle(Guid id, SponsorReviewLocalServiceRequest request, CancellationToken ct) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(id, User.GetUserId(), request, ct)));
}
