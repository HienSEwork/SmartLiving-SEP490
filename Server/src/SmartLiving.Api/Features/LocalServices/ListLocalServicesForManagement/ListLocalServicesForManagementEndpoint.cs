using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.LocalServices;

/// <summary>FE-18 All services for administrators (owner: VinhLT).</summary>
[ApiController]
[Tags("LocalServices")]
[Route("api/v1/local-services")]
[Authorize]
[Authorize(Roles = AppRoles.Admin)]
[Produces("application/json")]
public sealed class ListLocalServicesForManagementEndpoint(ListLocalServicesForManagementHandler handler) : ControllerBase
{
    [HttpGet("management")]
    public async Task<IActionResult> Handle(CancellationToken ct) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(ct)));
}
