using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Billing;

/// <summary>FE-09 UC-43 Generate Utility Bill for a room and period (owner: AnNCH).</summary>
[ApiController]
[Tags("Billing")]
[Route("api/v1/invoices")]
[Authorize(Roles = AppRoles.Owner)]
[Produces("application/json")]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
public sealed class GenerateUtilityBillEndpoint(GenerateUtilityBillHandler handler) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<InvoiceResponse>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Handle(GenerateUtilityBillRequest request, CancellationToken cancellationToken)
    {
        var bill = await handler.HandleAsync(User.GetActor(), request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse.Ok(bill, $"Đã tạo hóa đơn {bill.InvoiceNo}."));
    }
}
