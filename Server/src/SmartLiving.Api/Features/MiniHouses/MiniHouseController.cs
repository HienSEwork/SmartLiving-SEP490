using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;

namespace SmartLiving.Api.Features.MiniHouses;

/// <summary>FE-03 Mini-House (owner: HienNN).</summary>
[ApiController]
[Route("api/v1/minihouses")]
[Produces("application/json")]
public sealed class MiniHouseController(IMiniHouseService miniHouseService) : ControllerBase
{
    /// <summary>Public listing used by the landing page and guests.</summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<MiniHouseResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> List(CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await miniHouseService.ListAsync(cancellationToken)));

    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<MiniHouseResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await miniHouseService.GetByIdAsync(id, cancellationToken)));
}
