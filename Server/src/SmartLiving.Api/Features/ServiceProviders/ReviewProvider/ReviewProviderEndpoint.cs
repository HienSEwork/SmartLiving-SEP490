using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.ServiceProviders;

/// <summary>FE-17 Approve or reject a provider profile waiting for review (owner: VinhLT).</summary>
[ApiController]
[Tags("ServiceProviders")]
[Route("api/v1/providers")]
[Authorize]
[Authorize(Roles = AppRoles.Admin)]
[Produces("application/json")]
public sealed class ReviewProviderEndpoint(ReviewProviderHandler handler) : ControllerBase
{
    [HttpPost("{id:guid}/review")]
    public async Task<IActionResult> Handle(Guid id, ReviewProviderRequest request, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(id, User.GetUserId(), request, cancellationToken)));
}
