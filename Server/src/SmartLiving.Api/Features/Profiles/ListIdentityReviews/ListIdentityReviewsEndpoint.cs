using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Profiles;

/// <summary>FE-02 UC-10 follow-up (owner: AnNCH): replacement ID cards of the owner's residents, pending ones first.</summary>
[ApiController]
[Tags("Profiles")]
[Route("api/v1/identity-reviews")]
[Authorize(Roles = AppRoles.Owner)]
[Produces("application/json")]
public sealed class ListIdentityReviewsEndpoint(ListIdentityReviewsHandler handler) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<IdentityReviewResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Handle(CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(User.GetUserId(), cancellationToken)));
}
