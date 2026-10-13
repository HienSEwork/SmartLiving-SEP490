using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.LocalServices;

/// <summary>FE-18 Manage Service Categories: update (owner: VinhLT).</summary>
[ApiController]
[Tags("LocalServices")]
[Route("api/v1/local-services")]
[Authorize]
[Authorize(Roles = AppRoles.Admin)]
[Produces("application/json")]
public sealed class UpdateServiceCategoryEndpoint(ServiceCategoryService categories) : ControllerBase
{
    [HttpPut("categories/{id:guid}")]
    public async Task<IActionResult> Handle(Guid id, SaveServiceCategoryRequest request, CancellationToken ct) =>
        Ok(ApiResponse.Ok(await categories.SaveAsync(id, request, ct)));
}
