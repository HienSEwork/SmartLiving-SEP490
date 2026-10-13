using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.LocalServices;

/// <summary>FE-18 Manage Service Categories: delete an unused category (owner: VinhLT).</summary>
[ApiController]
[Tags("LocalServices")]
[Route("api/v1/local-services")]
[Authorize]
[Authorize(Roles = AppRoles.Admin)]
[Produces("application/json")]
public sealed class DeleteServiceCategoryEndpoint(DeleteServiceCategoryHandler handler) : ControllerBase
{
    [HttpDelete("categories/{id:guid}")]
    public async Task<IActionResult> Handle(Guid id, CancellationToken ct)
    {
        await handler.HandleAsync(id, ct);
        return Ok(ApiResponse.Ok(new { id }));
    }
}
