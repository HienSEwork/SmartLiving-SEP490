using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Ai;

public sealed class DiagnoseEquipmentFaultForm
{
    public Guid? RoomId { get; set; }
    public string? EquipmentType { get; set; }
    public string? Description { get; set; }
    public IFormFile? Image { get; set; }
}

[ApiController]
[Tags("Ai")]
[Route("api/v1/ai/diagnoses")]
[Authorize(Roles = AppRoles.Resident)]
[Produces("application/json")]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
public sealed class DiagnoseEquipmentFaultEndpoint(DiagnoseEquipmentFaultHandler handler) : ControllerBase
{
    [HttpPost]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(30 * 1024 * 1024)]
    [ProducesResponseType(typeof(ApiResponse<AiDiagnosisResponse>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Handle([FromForm] DiagnoseEquipmentFaultForm form, CancellationToken cancellationToken)
    {
        await using var stream = form.Image?.OpenReadStream();
        var image = form.Image is { } file && stream is not null
            ? new DiagnoseImage(stream, file.FileName, file.ContentType, file.Length)
            : null;
        var result = await handler.HandleAsync(User.GetActor(), form.RoomId, form.EquipmentType, form.Description, image, cancellationToken);
        var message = result.Fallback
            ? "Chưa chẩn đoán được tự động. Bạn có thể làm theo hướng dẫn an toàn hoặc tạo yêu cầu sửa chữa."
            : "Đã chẩn đoán xong.";
        return StatusCode(StatusCodes.Status201Created, ApiResponse.Ok(result, message));
    }
}
