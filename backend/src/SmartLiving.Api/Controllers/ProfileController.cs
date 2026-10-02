using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Extensions;
using SmartLiving.BLL.DTOs.Common;
using SmartLiving.BLL.DTOs.Profiles;
using SmartLiving.BLL.Services.Interfaces;

namespace SmartLiving.Api.Controllers;

/// <summary>FE-02 Profile of the signed-in user (owner: LocTT).</summary>
[ApiController]
[Route("api/v1/profile")]
[Authorize]
[Produces("application/json")]
public sealed class ProfileController(IProfileService profileService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<ProfileResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await profileService.GetAsync(User.GetUserId(), cancellationToken)));
}
