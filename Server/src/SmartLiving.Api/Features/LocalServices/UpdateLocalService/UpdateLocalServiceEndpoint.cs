using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.LocalServices;

/// <summary>FE-18 View and Update Local Service (owner: VinhLT).</summary>
[ApiController]
[Tags("LocalServices")]
[Route("api/v1/local-services")]
[Authorize]
[Authorize(Roles = AppRoles.Provider)]
[Produces("application/json")]
public sealed class UpdateLocalServiceEndpoint(UpdateLocalServiceHandler handler) : ControllerBase
{
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Handle(Guid id, SaveLocalServiceRequest request, CancellationToken ct) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(User.GetUserId(), id, request, ct)));
}
