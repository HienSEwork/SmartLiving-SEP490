using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Ai;

[ApiController]
[Tags("Ai")]
[Route("api/v1/ai/diagnoses")]
[Authorize(Roles = AppRoles.Owner + "," + AppRoles.Resident)]
[Produces("application/json")]
public sealed class ViewTroubleshootingGuidanceEndpoint(ViewTroubleshootingGuidanceHandler handler) : ControllerBase
{
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<AiDiagnosisResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Handle(Guid id, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(User.GetActor(), id, cancellationToken)));
}
