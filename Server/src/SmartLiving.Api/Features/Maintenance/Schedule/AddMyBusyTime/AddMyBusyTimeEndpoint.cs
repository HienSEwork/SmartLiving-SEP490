using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Maintenance;

/// <summary>FE-12 The signed-in technician blocks a time for every owner they work for (owner: PhucNV).</summary>
[ApiController]
[Tags("Maintenance Tasks")]
[Route("api/v1/maintenance/technicians/me/busy-times")]
[Authorize(Roles = AppRoles.Technician)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[Produces("application/json")]
public sealed class AddMyBusyTimeEndpoint(AddMyBusyTimeHandler handler) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<MyBusyTimeResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Handle(AddBusyTimeRequest request, CancellationToken cancellationToken) =>
        StatusCode(StatusCodes.Status201Created, ApiResponse.Ok(await handler.HandleAsync(User.GetActor(), request, cancellationToken),
            "Đã thêm lịch bận. Chủ nhà không thể hẹn bạn trong thời gian này."));
}
