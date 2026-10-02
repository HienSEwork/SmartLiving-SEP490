using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.BLL.Constants;
using SmartLiving.BLL.DTOs.Common;
using SmartLiving.BLL.DTOs.Occupancies;
using SmartLiving.BLL.Services.Interfaces;

namespace SmartLiving.Api.Controllers;

/// <summary>FE-06 (owner: HienNN).</summary>
[ApiController]
[Route("api/v1/occupancies")]
[Authorize(Roles = AppRoles.OwnerOrAdmin)]
[Produces("application/json")]
public sealed class OccupancyController(IOccupancyService occupancyService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<OccupancyResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> List(CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await occupancyService.ListAsync(cancellationToken)));

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<OccupancyResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await occupancyService.GetByIdAsync(id, cancellationToken)));
}
