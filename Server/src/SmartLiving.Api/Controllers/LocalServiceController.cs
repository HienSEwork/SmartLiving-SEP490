using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.BLL.Constants;
using SmartLiving.BLL.DTOs.Common;
using SmartLiving.BLL.DTOs.LocalServices;
using SmartLiving.BLL.Services.Interfaces;
using SmartLiving.Api.Extensions;

namespace SmartLiving.Api.Controllers;

/// <summary>FE-18 (owner: VinhLT).</summary>
[ApiController]
[Route("api/v1/local-services")]
[Authorize]
[Produces("application/json")]
public sealed class LocalServiceController(ILocalServiceService localServiceService) : ControllerBase
{
    [HttpGet("me")]
    [Authorize(Roles = AppRoles.Provider)]
    public async Task<IActionResult> Mine(CancellationToken ct) =>
        Ok(ApiResponse.Ok(await localServiceService.ListMineAsync(User.GetUserId(), ct)));

    [HttpGet("management")]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Management(CancellationToken ct) =>
        Ok(ApiResponse.Ok(await localServiceService.ListManagementAsync(ct)));

    [HttpPost]
    [Authorize(Roles = AppRoles.Provider)]
    public async Task<IActionResult> Create(SaveLocalServiceRequest request, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, ApiResponse.Ok(await localServiceService.CreateAsync(User.GetUserId(), request, ct)));

    [HttpPut("{id:guid}")]
    [Authorize(Roles = AppRoles.Provider)]
    public async Task<IActionResult> Update(Guid id, SaveLocalServiceRequest request, CancellationToken ct) =>
        Ok(ApiResponse.Ok(await localServiceService.UpdateAsync(User.GetUserId(), id, request, ct)));

    [HttpPost("{id:guid}/submit")]
    [Authorize(Roles = AppRoles.Provider)]
    public async Task<IActionResult> Submit(Guid id, CancellationToken ct) =>
        Ok(ApiResponse.Ok(await localServiceService.SubmitAsync(User.GetUserId(), id, ct)));

    [HttpPost("{id:guid}/publish")]
    [Authorize(Roles = AppRoles.Provider)]
    public async Task<IActionResult> Publish(Guid id, PublishLocalServiceRequest request, CancellationToken ct) =>
        Ok(ApiResponse.Ok(await localServiceService.PublishAsync(User.GetUserId(), id, request.Published, ct)));

    [HttpPost("{id:guid}/review")]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Review(Guid id, ReviewLocalServiceRequest request, CancellationToken ct) =>
        Ok(ApiResponse.Ok(await localServiceService.ReviewAsync(id, User.GetUserId(), request, ct)));

    [HttpGet("categories")]
    public async Task<IActionResult> Categories(CancellationToken ct) =>
        Ok(ApiResponse.Ok(await localServiceService.CategoriesAsync(User.IsInRole(AppRoles.Admin), ct)));

    [HttpPost("categories")]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> CreateCategory(SaveServiceCategoryRequest request, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, ApiResponse.Ok(await localServiceService.SaveCategoryAsync(null, request, ct)));

    [HttpPut("categories/{id:guid}")]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> UpdateCategory(Guid id, SaveServiceCategoryRequest request, CancellationToken ct) =>
        Ok(ApiResponse.Ok(await localServiceService.SaveCategoryAsync(id, request, ct)));

    [HttpDelete("categories/{id:guid}")]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> DeleteCategory(Guid id, CancellationToken ct)
    {
        await localServiceService.DeleteCategoryAsync(id, ct);
        return Ok(ApiResponse.Ok(new { id }));
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<LocalServiceResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> List(CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await localServiceService.ListAsync(cancellationToken)));

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<LocalServiceResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await localServiceService.GetByIdAsync(id, cancellationToken)));
}
