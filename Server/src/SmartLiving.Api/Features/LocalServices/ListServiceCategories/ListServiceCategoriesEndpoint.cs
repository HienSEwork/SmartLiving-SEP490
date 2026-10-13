using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.LocalServices;

/// <summary>FE-18 Service categories (administrators also see inactive ones) (owner: VinhLT).</summary>
[ApiController]
[Tags("LocalServices")]
[Route("api/v1/local-services")]
[Authorize]
[Produces("application/json")]
public sealed class ListServiceCategoriesEndpoint(ListServiceCategoriesHandler handler) : ControllerBase
{
    [HttpGet("categories")]
    public async Task<IActionResult> Handle(CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(User.IsInRole(AppRoles.Admin), cancellationToken)));
}
