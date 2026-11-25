using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.ServiceProviders;

/// <summary>FE-17 The signed-in provider resumes a profile it paused (owner: VinhLT).</summary>
[ApiController]
[Tags("ServiceProviders")]
[Route("api/v1/providers")]
[Authorize]
[Authorize(Roles = AppRoles.Provider)]
[Produces("application/json")]
public sealed class ResumeMyProviderEndpoint(ResumeMyProviderHandler handler) : ControllerBase
{
    [HttpPost("me/resume")]
    public async Task<IActionResult> Handle(CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(User.GetUserId(), cancellationToken)));
}
