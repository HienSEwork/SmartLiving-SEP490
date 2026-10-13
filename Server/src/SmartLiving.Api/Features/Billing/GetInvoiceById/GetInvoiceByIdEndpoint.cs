using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Billing;

/// <summary>FE-09 Get invoice by id (owner: PhucNV).</summary>
[ApiController]
[Tags("Billing")]
[Route("api/v1/invoices")]
[Authorize(Roles = AppRoles.OwnerOrAdmin)]
[Produces("application/json")]
public sealed class GetInvoiceByIdEndpoint(GetInvoiceByIdHandler handler) : ControllerBase
{
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<InvoiceResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Handle(Guid id, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(id, cancellationToken)));
}
