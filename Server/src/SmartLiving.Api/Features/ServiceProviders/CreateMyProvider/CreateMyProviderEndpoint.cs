using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.ServiceProviders;

/// <summary>FE-17 Register Service Provider Profile as a draft (owner: VinhLT).</summary>
[ApiController]
[Tags("ServiceProviders")]
[Route("api/v1/providers")]
[Authorize]
[Authorize(Roles = AppRoles.Provider)]
[Produces("application/json")]
public sealed class CreateMyProviderEndpoint(CreateMyProviderHandler handler) : ControllerBase
{
    [HttpPost("me")]
    public async Task<IActionResult> Handle(SaveProviderProfileRequest request, CancellationToken cancellationToken)
    {
        var profile = await handler.HandleAsync(User.GetUserId(), request, cancellationToken);
        return CreatedAtAction(nameof(GetMyProviderEndpoint.Handle), nameof(GetMyProviderEndpoint), null, ApiResponse.Ok(profile));
    }
}
