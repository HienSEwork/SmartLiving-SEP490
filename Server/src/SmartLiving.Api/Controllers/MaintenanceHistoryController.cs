using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Extensions;
using SmartLiving.BLL.Constants;
using SmartLiving.BLL.DTOs.Common;
using SmartLiving.BLL.DTOs.Maintenance;
using SmartLiving.BLL.Services.Interfaces;

namespace SmartLiving.Api.Controllers;

/// <summary>FE-13 Maintenance History Management (UC-60 … UC-64, owner: PhucNV).</summary>
[ApiController]
[Route("api/v1/maintenance/history")]
[Authorize]
[Produces("application/json")]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
public sealed class MaintenanceHistoryController(IMaintenanceHistoryService historyService) : ControllerBase
{
    /// <summary>UC-60 View Maintenance History.</summary>
    [HttpGet]
    [Authorize(Roles = AppRoles.OwnerOrAdmin)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<MaintenanceHistoryItemResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> List([FromQuery] MaintenanceHistoryQuery query, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await historyService.ListAsync(User.GetMaintenanceActor(), query, cancellationToken)));

    /// <summary>UC-61 View Maintenance Record Details (full timeline with actor and timestamp).</summary>
    [HttpGet("{id:guid}")]
    [Authorize(Roles = AppRoles.OwnerOrAdmin)]
    [ProducesResponseType(typeof(ApiResponse<MaintenanceRequestDetailResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await historyService.GetRecordAsync(User.GetMaintenanceActor(), id, cancellationToken)));

    /// <summary>UC-62 View Room and Equipment Maintenance History (<paramref name="category"/> narrows to one equipment type).</summary>
    [HttpGet("/api/v1/rooms/{id:guid}/maintenance-history")]
    [Authorize(Roles = AppRoles.OwnerOrAdmin)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<MaintenanceHistoryItemResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Room(Guid id, [FromQuery] string? category, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await historyService.ListForRoomAsync(User.GetMaintenanceActor(), id, category, cancellationToken)));

    /// <summary>UC-63 View My Maintenance History (resident: own requests; technician: handled tasks).</summary>
    [HttpGet("mine")]
    [Authorize(Roles = AppRoles.Resident + "," + AppRoles.Technician)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<MaintenanceHistoryItemResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Mine(CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await historyService.ListMineAsync(User.GetMaintenanceActor(), cancellationToken)));

    /// <summary>UC-64 Record Maintenance Assessment (cost responsibility; closes the record).</summary>
    [HttpPost("{id:guid}/assessment")]
    [Authorize(Roles = AppRoles.Owner)]
    [ProducesResponseType(typeof(ApiResponse<MaintenanceRequestDetailResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Assess(Guid id, RecordAssessmentRequest request, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await historyService.RecordAssessmentAsync(User.GetMaintenanceActor(), id, request, cancellationToken),
            "The assessment has been recorded."));
}
