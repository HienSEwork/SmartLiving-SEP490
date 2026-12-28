using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.ServiceReviews;

/// <summary>FE-18 A resident contacted a service through the app (owner: VinhLT).</summary>
[ApiController]
[Tags("ServiceReviews")]
[Route("api/v1/local-services")]
[Authorize]
[Authorize(Roles = AppRoles.Resident)]
[Produces("application/json")]
public sealed class RecordServiceContactEndpoint(RecordServiceContactHandler handler) : ControllerBase
{
    [HttpPost("{id:guid}/contacts")]
    public async Task<IActionResult> Handle(Guid id, RecordServiceContactRequest request, CancellationToken ct) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(User.GetUserId(), id, request, ct)));
}
