using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.BLL.Constants;
using SmartLiving.BLL.DTOs.Common;
using SmartLiving.BLL.DTOs.ServiceProviders;
using SmartLiving.BLL.Services.Interfaces;
using SmartLiving.Api.Extensions;

namespace SmartLiving.Api.Controllers;

/// <summary>FE-17 (owner: VinhLT).</summary>
[ApiController]
[Route("api/v1/providers")]
[Authorize]
[Produces("application/json")]
public sealed class ServiceProviderController(IServiceProviderService serviceProviderService) : ControllerBase
{
    [HttpGet("management")]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Management(CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await serviceProviderService.ListManagementAsync(cancellationToken)));

    [HttpPost("{id:guid}/review")]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Review(Guid id, ReviewProviderRequest request, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await serviceProviderService.ReviewAsync(id, User.GetUserId(), request, cancellationToken)));

    [HttpGet("me")]
    [Authorize(Roles = AppRoles.Provider)]
    public async Task<IActionResult> Mine(CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await serviceProviderService.GetMineAsync(User.GetUserId(), cancellationToken)));

    [HttpPost("me")]
    [Authorize(Roles = AppRoles.Provider)]
    public async Task<IActionResult> Create(SaveProviderProfileRequest request, CancellationToken cancellationToken)
    {
        var profile = await serviceProviderService.CreateAsync(User.GetUserId(), request, cancellationToken);
        return CreatedAtAction(nameof(Mine), ApiResponse.Ok(profile));
    }

    [HttpPut("me")]
    [Authorize(Roles = AppRoles.Provider)]
    public async Task<IActionResult> Update(SaveProviderProfileRequest request, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await serviceProviderService.UpdateMineAsync(User.GetUserId(), request, cancellationToken)));

    [HttpPost("me/submit")]
    [Authorize(Roles = AppRoles.Provider)]
    public async Task<IActionResult> Submit(CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await serviceProviderService.SubmitMineAsync(User.GetUserId(), cancellationToken)));

    [HttpPost("me/deactivate")]
    [Authorize(Roles = AppRoles.Provider)]
    public async Task<IActionResult> DeactivateMine(CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await serviceProviderService.DeactivateMineAsync(User.GetUserId(), cancellationToken)));

    [HttpPost("{id:guid}/deactivate")]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await serviceProviderService.DeactivateAsync(id, cancellationToken)));

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<ServiceProviderResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> List(CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await serviceProviderService.ListAsync(cancellationToken)));

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<ServiceProviderResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await serviceProviderService.GetByIdAsync(id, cancellationToken)));
}
