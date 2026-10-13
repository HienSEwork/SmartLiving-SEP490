using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.LocalServices;

/// <summary>FE-18 Manage Service Categories: create (owner: VinhLT).</summary>
[ApiController]
[Tags("LocalServices")]
[Route("api/v1/local-services")]
[Authorize]
[Authorize(Roles = AppRoles.Admin)]
[Produces("application/json")]
public sealed class CreateServiceCategoryEndpoint(ServiceCategoryService categories) : ControllerBase
{
    [HttpPost("categories")]
    public async Task<IActionResult> Handle(SaveServiceCategoryRequest request, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, ApiResponse.Ok(await categories.SaveAsync(null, request, ct)));
}
