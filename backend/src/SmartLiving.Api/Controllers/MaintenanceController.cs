using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Extensions;
using SmartLiving.BLL.Constants;
using SmartLiving.BLL.DTOs.Common;
using SmartLiving.BLL.DTOs.Maintenance;
using SmartLiving.BLL.Services.Interfaces;

namespace SmartLiving.Api.Controllers;

/// <summary>FE-10 Maintenance Request Management (UC-45 … UC-49, owner: PhucNV). Errors are mapped by ExceptionHandlingMiddleware.</summary>
[ApiController]
[Route("api/v1/maintenance/requests")]
[Authorize]
[Produces("application/json")]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
public sealed class MaintenanceController(IMaintenanceService maintenanceService) : ControllerBase
{
    private const string Viewers = AppRoles.Resident + "," + AppRoles.Owner + "," + AppRoles.Admin;

    /// <summary>UC-45 Create Maintenance Request (multipart form, up to 5 JPEG/PNG/WebP images of 5 MB).</summary>
    [HttpPost]
    [Authorize(Roles = AppRoles.Resident)]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(30 * 1024 * 1024)]
    [ProducesResponseType(typeof(ApiResponse<MaintenanceRequestDetailResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Create([FromForm] CreateMaintenanceRequestForm form, CancellationToken cancellationToken)
    {
        var request = new CreateMaintenanceRequest(form.RoomId, form.Category, form.Title, form.Description, form.Priority,
            form.PreferredTime, form.AiDiagnosisId);
        var result = await form.Images.WithUploadsAsync(images =>
            maintenanceService.CreateAsync(User.GetMaintenanceActor(), request, images, cancellationToken));
        return StatusCode(StatusCodes.Status201Created, ApiResponse.Ok(result, "Your maintenance request has been submitted."));
    }

    /// <summary>UC-46 View Maintenance Requests (resident: own; owner: managed Mini-Houses).</summary>
    [HttpGet]
    [Authorize(Roles = Viewers)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<MaintenanceRequestSummaryResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> List([FromQuery] MaintenanceRequestQuery query, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await maintenanceService.ListAsync(User.GetMaintenanceActor(), query, cancellationToken)));

    /// <summary>UC-47 View Maintenance Request Details.</summary>
    [HttpGet("{id:guid}")]
    [Authorize(Roles = Viewers + "," + AppRoles.Technician)]
    [ProducesResponseType(typeof(ApiResponse<MaintenanceRequestDetailResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await maintenanceService.GetDetailAsync(User.GetMaintenanceActor(), id, cancellationToken)));

    /// <summary>UC-48 Update Maintenance Request (only while Pending and unassigned).</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Roles = AppRoles.Resident)]
    [ProducesResponseType(typeof(ApiResponse<MaintenanceRequestDetailResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(Guid id, UpdateMaintenanceRequest request, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await maintenanceService.UpdateAsync(User.GetMaintenanceActor(), id, request, cancellationToken),
            "Your maintenance request has been updated."));

    /// <summary>UC-49 Cancel Maintenance Request (only while Pending).</summary>
    [HttpPost("{id:guid}/cancel")]
    [Authorize(Roles = AppRoles.Resident)]
    [ProducesResponseType(typeof(ApiResponse<MaintenanceRequestDetailResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Cancel(Guid id, CancelMaintenanceRequest? request, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await maintenanceService.CancelAsync(User.GetMaintenanceActor(), id,
            request ?? new CancelMaintenanceRequest(null), cancellationToken), "Your maintenance request has been cancelled."));
}

/// <summary>Multipart body of UC-45.</summary>
public sealed class CreateMaintenanceRequestForm
{
    public Guid? RoomId { get; set; }
    public string? Category { get; set; }
    public string? Title { get; set; }
    public string? Description { get; set; }
    public string? Priority { get; set; }
    public DateTime? PreferredTime { get; set; }
    public Guid? AiDiagnosisId { get; set; }
    public IFormFileCollection? Images { get; set; }
}
