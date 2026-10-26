using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.MiniHouses;

/// <summary>FE-03 Administrator approves or rejects a Mini-House waiting for verification (owner: HienNN).</summary>
[ApiController]
[Tags("MiniHouses")]
[Route("api/v1/minihouses/{id:guid}/review")]
[Authorize(Roles = AppRoles.Admin)]
[Produces("application/json")]
public sealed class ReviewMiniHouseVerificationEndpoint(ReviewMiniHouseVerificationHandler handler) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<MiniHouseResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Handle(Guid id, ReviewMiniHouseVerificationRequest request, CancellationToken cancellationToken)
    {
        var house = await handler.HandleAsync(id, User.GetUserId(), request, cancellationToken);
        return Ok(ApiResponse.Ok(house, request.Approved ? "Đã duyệt nhà trọ." : "Đã từ chối hồ sơ nhà trọ."));
    }
}
