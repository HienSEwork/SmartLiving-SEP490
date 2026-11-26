using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.ServiceProviders;

/// <summary>FE-17 An owner with a verified Mini-House or an administrator issues a provider invitation code (owner: VinhLT).</summary>
[ApiController]
[Tags("ServiceProviders")]
[Route("api/v1/providers")]
[Authorize]
[Authorize(Roles = AppRoles.OwnerOrAdmin)]
[Produces("application/json")]
public sealed class CreateProviderInvitationEndpoint(CreateProviderInvitationHandler handler) : ControllerBase
{
    [HttpPost("invitations")]
    public async Task<IActionResult> Handle(CreateProviderInvitationRequest request, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(User.GetActor(), request, cancellationToken)));
}
