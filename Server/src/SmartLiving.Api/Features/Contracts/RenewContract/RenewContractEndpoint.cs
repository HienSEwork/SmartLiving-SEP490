using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Contracts;

/// <summary>FE-22 Renew contract (owner: HienNN).</summary>
[ApiController]
[Tags("Contracts")]
[Route("api/v1/contracts/{id:guid}/renew")]
[Authorize(Roles = AppRoles.Owner)]
[Produces("application/json")]
public sealed class RenewContractEndpoint(RenewContractHandler handler) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<ContractResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Handle(Guid id, RenewContractRequest request, CancellationToken cancellationToken) =>
        StatusCode(StatusCodes.Status201Created,
            ApiResponse.Ok(await handler.HandleAsync(id, request, User.GetUserId(), cancellationToken), "Đã gia hạn hợp đồng."));
}
