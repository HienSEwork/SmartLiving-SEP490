using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.BLL.Constants;
using SmartLiving.BLL.DTOs.Common;
using SmartLiving.BLL.DTOs.Rooms;
using SmartLiving.BLL.Services.Interfaces;
using SmartLiving.Api.Extensions;

namespace SmartLiving.Api.Controllers;

/// <summary>FE-04 (owner: VinhLT).</summary>
[ApiController]
[Route("api/v1/rooms")]
[Authorize(Roles = AppRoles.OwnerOrAdmin)]
[Produces("application/json")]
public sealed class RoomController(IRoomService roomService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<RoomResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> List([FromQuery] Guid? miniHouseId, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await roomService.ListAsync(User.GetUserId(), User.IsInRole(AppRoles.Admin), miniHouseId, cancellationToken)));

    [HttpGet("houses")]
    public async Task<IActionResult> Houses(CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await roomService.ListHousesAsync(User.GetUserId(), User.IsInRole(AppRoles.Admin), cancellationToken)));

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<RoomResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await roomService.GetByIdAsync(id, User.GetUserId(), User.IsInRole(AppRoles.Admin), cancellationToken)));

    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<RoomResponse>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateRoomRequest request, CancellationToken cancellationToken)
    {
        var room = await roomService.CreateAsync(request, User.GetUserId(), User.IsInRole(AppRoles.Admin), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = room.Id }, ApiResponse.Ok(room));
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, UpdateRoomRequest request, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await roomService.UpdateAsync(id, request, User.GetUserId(), User.IsInRole(AppRoles.Admin), cancellationToken)));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await roomService.DeleteAsync(id, User.GetUserId(), User.IsInRole(AppRoles.Admin), cancellationToken);
        return NoContent();
    }
}
