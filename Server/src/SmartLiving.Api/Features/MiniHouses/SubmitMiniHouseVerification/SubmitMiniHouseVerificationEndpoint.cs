using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.MiniHouses;

/// <summary>FE-03 Submit Mini-House for verification (owner: HienNN).</summary>
[ApiController]
[Tags("MiniHouses")]
[Route("api/v1/minihouses/{id:guid}/submit-verification")]
[Authorize(Roles = AppRoles.OwnerOrAdmin)]
[Produces("application/json")]
public sealed class SubmitMiniHouseVerificationEndpoint(SubmitMiniHouseVerificationHandler handler) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<MiniHouseResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Handle(Guid id, CancellationToken cancellationToken)
    {
        var house = await handler.HandleAsync(
            id,
            User.GetUserId(),
            User.IsInRole(AppRoles.Admin),
            cancellationToken);

        return Ok(ApiResponse.Ok(house, "Toà nhà đã được gửi phê duyệt thành công. Quản trị viên sẽ tiến hành kiểm định hồ sơ."));
    }
}
