using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Extensions;
using SmartLiving.BLL.Constants;
using SmartLiving.BLL.DTOs.Common;
using SmartLiving.BLL.DTOs.Maintenance;
using SmartLiving.BLL.Services.Interfaces;

namespace SmartLiving.Api.Controllers;

/// <summary>FE-11 Maintenance Assignment Management (UC-50, UC-52 … UC-54, owner: PhucNV).</summary>
[ApiController]
[Route("api/v1/maintenance")]
[Authorize]
[Produces("application/json")]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
public sealed class MaintenanceAssignmentController(IMaintenanceAssignmentService assignmentService) : ControllerBase
{
    /// <summary>UC-50 View Pending Maintenance Requests (unassigned requests of managed Mini-Houses).</summary>
    [HttpGet("board")]
    [Authorize(Roles = AppRoles.OwnerOrAdmin)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<MaintenanceRequestSummaryResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Board([FromQuery] MaintenanceBoardQuery query, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await assignmentService.GetBoardAsync(User.GetMaintenanceActor(), query, cancellationToken)));

    /// <summary>UC-52 Assign Technician.</summary>
    [HttpPost("requests/{id:guid}/assign")]
    [Authorize(Roles = AppRoles.Owner)]
    [ProducesResponseType(typeof(ApiResponse<MaintenanceRequestDetailResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Assign(Guid id, AssignTechnicianRequest request, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await assignmentService.AssignAsync(User.GetMaintenanceActor(), id, request, cancellationToken),
            "The technician has been assigned."));

    /// <summary>UC-53 Reassign Technician.</summary>
    [HttpPost("assignments/{id:guid}/reassign")]
    [Authorize(Roles = AppRoles.Owner)]
    [ProducesResponseType(typeof(ApiResponse<MaintenanceRequestDetailResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Reassign(Guid id, ReassignTechnicianRequest request, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await assignmentService.ReassignAsync(User.GetMaintenanceActor(), id, request, cancellationToken),
            "The request has been reassigned."));

    /// <summary>UC-54 Cancel Maintenance Assignment (the request returns to Pending).</summary>
    [HttpPost("assignments/{id:guid}/cancel")]
    [Authorize(Roles = AppRoles.Owner)]
    [ProducesResponseType(typeof(ApiResponse<MaintenanceRequestDetailResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Cancel(Guid id, CancelMaintenanceRequest? request, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await assignmentService.CancelAsync(User.GetMaintenanceActor(), id,
            request ?? new CancelMaintenanceRequest(null), cancellationToken), "The assignment has been cancelled."));
}
