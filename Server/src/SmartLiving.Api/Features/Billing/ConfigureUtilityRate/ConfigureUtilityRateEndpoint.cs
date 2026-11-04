using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Billing;

/// <summary>FE-09 UC-39 Configure Electricity Rate / UC-40 Configure Water Rate of a Mini-House (owner: AnNCH).</summary>
[ApiController]
[Tags("Billing")]
[Route("api/v1/tariffs")]
[Authorize(Roles = AppRoles.Owner)]
[Produces("application/json")]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
public sealed class ConfigureUtilityRateEndpoint(ConfigureUtilityRateHandler handler) : ControllerBase
{
    [HttpPut]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<UtilityRateResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Handle(ConfigureUtilityRateRequest request, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(User.GetActor(), request, cancellationToken), "Đã lưu đơn giá."));
}
