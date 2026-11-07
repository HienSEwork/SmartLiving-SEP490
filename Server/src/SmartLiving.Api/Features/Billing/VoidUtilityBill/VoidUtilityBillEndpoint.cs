using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Billing;

/// <summary>FE-09 (owner: AnNCH): the owner cancels a wrong utility bill that no monthly due charges yet (status Void).</summary>
[ApiController]
[Tags("Billing")]
[Route("api/v1/invoices")]
[Authorize(Roles = AppRoles.Owner)]
[Produces("application/json")]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
public sealed class VoidUtilityBillEndpoint(VoidUtilityBillHandler handler) : ControllerBase
{
    [HttpPost("{id:guid}/void")]
    [ProducesResponseType(typeof(ApiResponse<InvoiceResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Handle(Guid id, VoidUtilityBillRequest request, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(User.GetActor(), id, request, cancellationToken), "Đã hủy hóa đơn."));
}
