using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Ai;

[ApiController]
[Tags("Ai")]
[Route("api/v1/ai/diagnoses")]
[Authorize(Roles = AppRoles.Resident)]
[Produces("application/json")]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
public sealed class DeleteOldDiagnosesEndpoint(DeleteOldDiagnosesHandler handler) : ControllerBase
{
    [HttpDelete]
    [ProducesResponseType(typeof(ApiResponse<DeleteDiagnosesResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Handle([FromQuery] int? olderThanDays, CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(User.GetActor(), olderThanDays, cancellationToken);
        return Ok(ApiResponse.Ok(result, $"Đã xoá {result.DeletedCount} chẩn đoán cũ."));
    }
}
