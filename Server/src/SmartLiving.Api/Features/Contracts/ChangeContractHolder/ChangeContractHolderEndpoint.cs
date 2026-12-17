using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Contracts;

/// <summary>FE-22 Move a contract to another person of the room (owner: HienNN).</summary>
[ApiController]
[Tags("Contracts")]
[Route("api/v1/contracts/{id:guid}/holder-change")]
[Authorize(Roles = AppRoles.Owner)]
[Produces("application/json")]
public sealed class ChangeContractHolderEndpoint(ChangeContractHolderHandler handler) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<ContractResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Handle(Guid id, ChangeContractHolderRequest request, CancellationToken cancellationToken) =>
        StatusCode(StatusCodes.Status201Created,
            ApiResponse.Ok(await handler.HandleAsync(id, request, User.GetUserId(), cancellationToken), "Đã đổi người đứng tên hợp đồng."));
}
