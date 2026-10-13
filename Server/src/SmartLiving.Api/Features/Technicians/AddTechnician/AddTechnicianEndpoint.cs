using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Technicians;

/// <summary>FE-14 UC-65 Add Technician (owner: PhucNV).</summary>
[ApiController]
[Tags("Technicians")]
[Route("api/v1/technicians")]
[Authorize]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
[Authorize(Roles = AppRoles.Owner)]
[Produces("application/json")]
public sealed class AddTechnicianEndpoint(AddTechnicianHandler handler) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<TechnicianDetailResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Handle(CreateTechnicianRequest request, CancellationToken cancellationToken) =>
        StatusCode(StatusCodes.Status201Created,
            ApiResponse.Ok(await handler.HandleAsync(User.GetActor(), request, cancellationToken),
                "The technician has been added."));
}
