using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Extensions;
using SmartLiving.BLL.Constants;
using SmartLiving.BLL.DTOs.Common;
using SmartLiving.BLL.DTOs.Technicians;
using SmartLiving.BLL.Services.Interfaces;

namespace SmartLiving.Api.Controllers;

/// <summary>FE-14 Technician Management (UC-51, UC-65 … UC-69, owner: PhucNV).</summary>
[ApiController]
[Route("api/v1/technicians")]
[Authorize]
[Produces("application/json")]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
public sealed class TechnicianController(ITechnicianService technicianService) : ControllerBase
{
    /// <summary>UC-51 View Available Technicians (assignment picker).</summary>
    [HttpGet("available")]
    [Authorize(Roles = AppRoles.Owner)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<TechnicianResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Available([FromQuery] string? specialty, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await technicianService.ListAvailableAsync(User.GetMaintenanceActor(), specialty, cancellationToken)));

    /// <summary>UC-65 Add Technician.</summary>
    [HttpPost]
    [Authorize(Roles = AppRoles.Owner)]
    [ProducesResponseType(typeof(ApiResponse<TechnicianDetailResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(CreateTechnicianRequest request, CancellationToken cancellationToken) =>
        StatusCode(StatusCodes.Status201Created,
            ApiResponse.Ok(await technicianService.CreateAsync(User.GetMaintenanceActor(), request, cancellationToken),
                "The technician has been added."));

    /// <summary>UC-66 View Technician List.</summary>
    [HttpGet]
    [Authorize(Roles = AppRoles.OwnerOrAdmin)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<TechnicianResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> List([FromQuery] TechnicianQuery query, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await technicianService.ListAsync(User.GetMaintenanceActor(), query, cancellationToken)));

    /// <summary>UC-66 View Technician Details (with open assignments).</summary>
    [HttpGet("{id:guid}")]
    [Authorize(Roles = AppRoles.OwnerOrAdmin)]
    [ProducesResponseType(typeof(ApiResponse<TechnicianDetailResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await technicianService.GetAsync(User.GetMaintenanceActor(), id, cancellationToken)));

    /// <summary>UC-67 Update Technician Information.</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Roles = AppRoles.Owner)]
    [ProducesResponseType(typeof(ApiResponse<TechnicianDetailResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(Guid id, UpdateTechnicianRequest request, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await technicianService.UpdateAsync(User.GetMaintenanceActor(), id, request, cancellationToken),
            "The technician has been updated."));

    /// <summary>UC-68 Profile of the signed-in technician (shows the current availability).</summary>
    [HttpGet("me")]
    [Authorize(Roles = AppRoles.Technician)]
    [ProducesResponseType(typeof(ApiResponse<TechnicianResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Me(CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await technicianService.GetMyProfileAsync(User.GetMaintenanceActor(), cancellationToken)));

    /// <summary>UC-68 Update Technician Availability (the signed-in technician).</summary>
    [HttpPut("me/availability")]
    [Authorize(Roles = AppRoles.Technician)]
    [ProducesResponseType(typeof(ApiResponse<TechnicianResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateMyAvailability(UpdateAvailabilityRequest request, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await technicianService.UpdateMyAvailabilityAsync(User.GetMaintenanceActor(), request, cancellationToken),
            "Your availability has been updated."));

    /// <summary>UC-69 Activate or Deactivate Technician.</summary>
    [HttpPost("{id:guid}/status")]
    [Authorize(Roles = AppRoles.Owner)]
    [ProducesResponseType(typeof(ApiResponse<TechnicianDetailResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ChangeStatus(Guid id, ChangeTechnicianStatusRequest request, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await technicianService.ChangeStatusAsync(User.GetMaintenanceActor(), id, request, cancellationToken),
            "The technician status has been updated."));
}
