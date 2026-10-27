using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Payments;

/// <summary>FE-23 (owner: AnNCH): the owner creates the monthly dues of a period for every active contract (BR-48).</summary>
[ApiController]
[Tags("Payments")]
[Route("api/v1/dues")]
[Authorize(Roles = AppRoles.Owner)]
[Produces("application/json")]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
public sealed class GenerateDuesEndpoint(GenerateDuesHandler handler) : ControllerBase
{
    [HttpPost("generate")]
    [ProducesResponseType(typeof(ApiResponse<GenerateDuesResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Handle(GenerateDuesRequest request, CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(User.GetActor(), request, cancellationToken);
        return Ok(ApiResponse.Ok(result, $"{result.CreatedCount} due(s) created for {result.PeriodMonth}."));
    }
}
