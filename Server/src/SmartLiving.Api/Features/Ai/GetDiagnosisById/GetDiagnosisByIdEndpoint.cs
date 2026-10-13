using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Ai;

/// <summary>FE-21 Get diagnosis by id (owner: AnNCH).</summary>
[ApiController]
[Tags("Ai")]
[Route("api/v1/ai/diagnoses")]
[Authorize(Roles = AppRoles.OwnerOrAdmin)]
[Produces("application/json")]
public sealed class GetDiagnosisByIdEndpoint(GetDiagnosisByIdHandler handler) : ControllerBase
{
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<AiDiagnosisResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Handle(Guid id, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(id, cancellationToken)));
}
