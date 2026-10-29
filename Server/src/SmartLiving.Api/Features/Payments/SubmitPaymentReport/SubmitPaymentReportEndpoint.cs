using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Payments;

/// <summary>
/// FE-23 extension (owner: AnNCH): the resident reports a payment made outside the system (bank transfer or cash
/// handed over), in full or in part, optionally with a receipt. It stays Pending until the owner confirms it (UC-109).
/// </summary>
[ApiController]
[Tags("Payments")]
[Route("api/v1/dues")]
[Authorize(Roles = AppRoles.Resident)]
[Produces("application/json")]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
public sealed class SubmitPaymentReportEndpoint(SubmitPaymentReportHandler handler) : ControllerBase
{
    [HttpPost("{id:guid}/payment-reports")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(PaymentEvidence.MaxUploadBytes)]
    [ProducesResponseType(typeof(ApiResponse<DueDetailResponse>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Handle(Guid id, [FromForm] SubmitPaymentReportForm form, CancellationToken cancellationToken)
    {
        await using var content = form.Evidence?.OpenReadStream() ?? Stream.Null;
        var evidence = form.Evidence is null ? null : new EvidenceUpload(content, form.Evidence.FileName, form.Evidence.Length);
        var request = new SubmitPaymentReportRequest(form.Amount, form.Method, form.ReferenceCode, form.PaidAt);
        var result = await handler.HandleAsync(User.GetActor(), id, request, evidence, cancellationToken);
        return StatusCode(StatusCodes.Status201Created,
            ApiResponse.Ok(result, "Your payment has been sent to the owner for confirmation."));
    }
}

/// <summary>Multipart form of <see cref="SubmitPaymentReportEndpoint"/>.</summary>
public sealed class SubmitPaymentReportForm
{
    /// <summary>Amount paid (whole VND); the full payable amount or a part of it.</summary>
    public decimal? Amount { get; set; }
    /// <summary>Cash or BankTransfer.</summary>
    public string? Method { get; set; }
    /// <summary>Bank reference (required for BankTransfer).</summary>
    public string? ReferenceCode { get; set; }
    /// <summary>When the money was paid; defaults to now.</summary>
    public DateTime? PaidAt { get; set; }
    /// <summary>Optional receipt: JPEG, PNG or PDF up to 5 MB.</summary>
    public IFormFile? Evidence { get; set; }
}
