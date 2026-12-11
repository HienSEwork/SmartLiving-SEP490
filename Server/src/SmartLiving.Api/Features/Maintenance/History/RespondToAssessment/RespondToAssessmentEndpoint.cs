using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Maintenance;

/// <summary>FE-13 BR-38 Resident confirms or disputes the repair cost assessed above what they agreed (owner: PhucNV).</summary>
[ApiController]
[Tags("Maintenance")]
[Route("api/v1/maintenance/history")]
[Authorize(Roles = AppRoles.Resident)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
[Produces("application/json")]
public sealed class RespondToAssessmentEndpoint(RespondToAssessmentHandler handler) : ControllerBase
{
    [HttpPost("{id:guid}/assessment/resident-response")]
    [ProducesResponseType(typeof(ApiResponse<MaintenanceRequestDetailResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Handle(Guid id, ResidentCostAnswerRequest request, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(User.GetActor(), id, request, cancellationToken), "Your answer has been recorded."));
}
