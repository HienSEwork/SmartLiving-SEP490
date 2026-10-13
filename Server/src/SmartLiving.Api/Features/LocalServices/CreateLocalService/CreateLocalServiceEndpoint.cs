using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.LocalServices;

/// <summary>FE-18 Create Local Service as a draft (owner: VinhLT).</summary>
[ApiController]
[Tags("LocalServices")]
[Route("api/v1/local-services")]
[Authorize]
[Authorize(Roles = AppRoles.Provider)]
[Produces("application/json")]
public sealed class CreateLocalServiceEndpoint(CreateLocalServiceHandler handler) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Handle(SaveLocalServiceRequest request, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, ApiResponse.Ok(await handler.HandleAsync(User.GetUserId(), request, ct)));
}
