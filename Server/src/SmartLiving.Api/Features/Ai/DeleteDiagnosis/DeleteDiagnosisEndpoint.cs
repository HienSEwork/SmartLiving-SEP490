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
public sealed class DeleteDiagnosisEndpoint(DeleteDiagnosisHandler handler) : ControllerBase
{
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Handle(Guid id, CancellationToken cancellationToken)
    {
        await handler.HandleAsync(User.GetActor(), id, cancellationToken);
        return Ok(ApiResponse.Ok<object?>(null, "Đã xoá chẩn đoán."));
    }
}
