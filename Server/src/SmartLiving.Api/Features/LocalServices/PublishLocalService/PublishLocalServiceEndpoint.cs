using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.LocalServices;

/// <summary>FE-18 Publish or Unpublish Local Service (owner: VinhLT).</summary>
[ApiController]
[Tags("LocalServices")]
[Route("api/v1/local-services")]
[Authorize]
[Authorize(Roles = AppRoles.Provider)]
[Produces("application/json")]
public sealed class PublishLocalServiceEndpoint(PublishLocalServiceHandler handler) : ControllerBase
{
    [HttpPost("{id:guid}/publish")]
    public async Task<IActionResult> Handle(Guid id, PublishLocalServiceRequest request, CancellationToken ct) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(User.GetUserId(), id, request.Published, ct)));
}
