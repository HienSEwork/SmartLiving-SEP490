using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Payments;

/// <summary>FE-23 (owner: AnNCH): the receipt attached to a payment, for the managing owner and the resident (BR-09 private file).</summary>
[ApiController]
[Tags("Payments")]
[Route("api/v1/payments")]
[Authorize(Roles = AppRoles.Owner + "," + AppRoles.Resident)]
public sealed class GetPaymentEvidenceEndpoint(GetPaymentEvidenceHandler handler) : ControllerBase
{
    [HttpGet("{id:guid}/evidence")]
    [ProducesResponseType(typeof(FileStreamResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Handle(Guid id, CancellationToken cancellationToken)
    {
        var file = await handler.HandleAsync(User.GetActor(), id, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }
}
