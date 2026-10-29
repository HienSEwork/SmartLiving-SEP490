using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Contracts;

/// <summary>FE-22 Create rental contract (owner: HienNN).</summary>
[ApiController]
[Tags("Contracts")]
[Route("api/v1/contracts")]
[Authorize(Roles = AppRoles.Owner)]
[Produces("application/json")]
public sealed class CreateContractEndpoint(CreateContractHandler handler) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<ContractResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Handle(CreateContractRequest request, CancellationToken cancellationToken) =>
        StatusCode(StatusCodes.Status201Created,
            ApiResponse.Ok(await handler.HandleAsync(request, User.GetUserId(), cancellationToken), "Đã tạo hợp đồng nháp."));
}
