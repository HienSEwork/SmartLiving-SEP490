using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.ServiceProviders;

/// <summary>FE-17 Administrator suspends a provider profile with a reason (owner: VinhLT).</summary>
[ApiController]
[Tags("ServiceProviders")]
[Route("api/v1/providers")]
[Authorize]
[Authorize(Roles = AppRoles.Admin)]
[Produces("application/json")]
public sealed class DeactivateProviderEndpoint(DeactivateProviderHandler handler) : ControllerBase
{
    [HttpPost("{id:guid}/deactivate")]
    public async Task<IActionResult> Handle(Guid id, SuspendProviderRequest request, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(id, User.GetUserId(), request, cancellationToken)));
}
