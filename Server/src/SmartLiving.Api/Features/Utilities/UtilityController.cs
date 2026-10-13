using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Utilities;

/// <summary>FE-07/FE-08 (owner: PhucNV).</summary>
[ApiController]
[Route("api/v1/utility/readings")]
[Authorize(Roles = AppRoles.OwnerOrAdmin)]
[Produces("application/json")]
public sealed class UtilityController(IUtilityService utilityService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<MeterReadingResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> List(CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await utilityService.ListAsync(cancellationToken)));

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<MeterReadingResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await utilityService.GetByIdAsync(id, cancellationToken)));
}
