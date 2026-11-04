using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Billing;

/// <summary>FE-09 UC-43 for every room of a period at once: each ready room gets its bill (owner: AnNCH).</summary>
[ApiController]
[Tags("Billing")]
[Route("api/v1/invoices")]
[Authorize(Roles = AppRoles.Owner)]
[Produces("application/json")]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
public sealed class GenerateUtilityBillsEndpoint(GenerateUtilityBillsHandler handler) : ControllerBase
{
    [HttpPost("batch")]
    [ProducesResponseType(typeof(ApiResponse<GenerateBillsResponse>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Handle(GenerateUtilityBillsRequest request, CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(User.GetActor(), request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse.Ok(result, $"Đã tạo {result.Created.Count} hóa đơn."));
    }
}
