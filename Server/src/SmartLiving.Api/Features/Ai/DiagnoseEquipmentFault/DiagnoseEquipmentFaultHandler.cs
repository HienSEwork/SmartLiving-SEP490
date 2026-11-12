using SmartLiving.Api.Common;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Ai;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;
using SmartLiving.Infrastructure.Storage;

namespace SmartLiving.Api.Features.Ai;

public sealed record DiagnoseImage(Stream Content, string FileName, string? ContentType, long Length);

public sealed partial class DiagnoseEquipmentFaultHandler(
    IAiDiagnosisRepository diagnoses,
    IResidentRepository residents,
    IOccupancyRepository occupancies,
    IAiDiagnosisClient ai,
    IFileStorage storage,
    IUnitOfWork unitOfWork,
    TimeProvider clock,
    ILogger<DiagnoseEquipmentFaultHandler> logger)
{
    public const long MaxImageBytes = 5 * 1024 * 1024;
    public const int MaxDescription = 500;
    public const int MaxEquipment = 80;
    private static readonly TimeSpan AiTimeout = TimeSpan.FromSeconds(8);

    public const string OtherEquipment = "Khác";

    private static readonly Dictionary<string, string> EquipmentNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ["AIR_CONDITIONER"] = "Máy lạnh / điều hoà",
        ["WATER_HEATER"] = "Bình nóng lạnh",
        ["FRIDGE_WASHER"] = "Tủ lạnh / máy giặt",
        ["ELECTRICAL"] = "Điện & chiếu sáng",
        ["PLUMBING"] = "Vòi nước / bồn / ống nước",
        ["NETWORK"] = "Internet & thiết bị mạng",
    };

    public static string? Seen(string? detected, string? chosen) =>
        detected is not null && EquipmentNames.TryGetValue(detected, out var name) ? name
        : chosen ?? (string.Equals(detected, "OTHER", StringComparison.OrdinalIgnoreCase) ? OtherEquipment : null);

    private static readonly string[] FallbackSteps =
    [
        "Tắt thiết bị và ngắt nguồn điện nếu làm được một cách an toàn.",
        "Không tự tháo thiết bị, không chạm vào dây điện hở hoặc chỗ bị ướt.",
        "Chụp lại tình trạng thiết bị và tạo yêu cầu sửa chữa để kỹ thuật viên kiểm tra.",
    ];

    public async Task<AiDiagnosisResponse> HandleAsync(Actor actor, Guid? roomId, string? equipmentType, string? description,
        DiagnoseImage? image, CancellationToken cancellationToken)
    {
        var equipment = Optional(equipmentType, MaxEquipment, "equipmentType", "Loại thiết bị");
        var note = Optional(description, MaxDescription, "description", "Mô tả");
        var (bytes, kind) = await ReadImageAsync(image, cancellationToken);
        var occupancy = await ResolveOccupancyAsync(actor.UserId, roomId, cancellationToken);

        var result = await DiagnoseAsync(bytes, string.Join(". ", new[] { equipment, note }.OfType<string>()), cancellationToken);

        using var content = new MemoryStream(bytes, writable: false);
        var path = await storage.StorePrivateAsync(content, $"diagnosis{kind.Extension}", kind.ContentType, cancellationToken);
        var seen = Seen(result?.Equipment, equipment);
        var diagnosis = new AiDiagnosis(Guid.NewGuid(), occupancy.ResidentId, occupancy.RoomId, path, seen, clock.GetUtcNow().UtcDateTime);
        if (result is null)
        {
            diagnosis.RecordResult(null, null, string.Join('\n', FallbackSteps), AiDiagnosisResponse.FallbackModel, true);
        }
        else
        {
            var confidence = Math.Round((decimal)Math.Clamp(result.Confidence, 0, 1), 4);
            var technician = result.RequiresTechnician || confidence < AiDiagnosisResponse.MinConfidence;
            var steps = result.Guidance.Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s.Trim()).Distinct().ToList();
            if (steps.Count == 0)
            {
                steps.AddRange(FallbackSteps);
            }
            else if (technician && !steps.Exists(s => s.Contains("yêu cầu sửa chữa", StringComparison.OrdinalIgnoreCase)))
            {
                steps.Add(FallbackSteps[^1]);
            }
            diagnosis.RecordResult(result.FaultLabel, confidence, string.Join('\n', steps), "ai-service", technician);
        }

        await diagnoses.AddAsync(diagnosis, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return AiDiagnosisResponse.From(diagnosis);
    }

    private async Task<AiDiagnosisResult?> DiagnoseAsync(byte[] bytes, string? note, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(AiTimeout);
        try
        {
            using var content = new MemoryStream(bytes, writable: false);
            return await ai.DiagnoseAsync(content, note, timeout.Token);
        }
        catch (HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.UnprocessableEntity)
        {
            throw new BusinessException(ErrorKind.Validation, "MSG03", "Ảnh không đọc được hoặc quá nhỏ để nhận dạng, hãy chụp lại rõ hơn.", "image");
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested && ex is HttpRequestException or TaskCanceledException
                                       or System.Text.Json.JsonException or InvalidOperationException)
        {
            LogAiUnavailable(logger, ex);
            return null;
        }
    }

    private static async Task<(byte[] Bytes, (string ContentType, string Extension) Kind)> ReadImageAsync(DiagnoseImage? image,
        CancellationToken cancellationToken)
    {
        if (image is null || image.Length == 0)
        {
            throw new BusinessException(ErrorKind.Validation, "MSG02", "Vui lòng chọn ảnh thiết bị.", "image");
        }
        if (image.Length > MaxImageBytes)
        {
            throw BadImage();
        }
        using var buffer = new MemoryStream();
        await image.Content.CopyToAsync(buffer, cancellationToken);
        var bytes = buffer.ToArray();
        return (bytes, KindOf(bytes) ?? throw BadImage());
    }

    private static (string ContentType, string Extension)? KindOf(byte[] b) => b switch
    {
        [0xFF, 0xD8, 0xFF, ..] => ("image/jpeg", ".jpg"),
        [0x89, 0x50, 0x4E, 0x47, ..] => ("image/png", ".png"),
        [0x52, 0x49, 0x46, 0x46, _, _, _, _, 0x57, 0x45, 0x42, 0x50, ..] => ("image/webp", ".webp"),
        _ => null,
    };

    private async Task<Occupancy> ResolveOccupancyAsync(Guid userId, Guid? roomId, CancellationToken cancellationToken)
    {
        var ids = (await residents.FindAsync(r => r.UserId == userId && r.Status == ActiveStatus.Active, cancellationToken))
            .Select(r => r.Id)
            .ToList();
        var active = ids.Count == 0
            ? []
            : await occupancies.FindAsync(o => ids.Contains(o.ResidentId) && o.Status == OccupancyStatus.Active, cancellationToken);
        if (roomId is { } id)
        {
            return active.FirstOrDefault(o => o.RoomId == id) ?? throw NotOccupied();
        }
        return active.Count switch
        {
            0 => throw NotOccupied(),
            1 => active[0],
            _ => throw new BusinessException(ErrorKind.Validation, "MSG02", "Vui lòng chọn phòng.", "roomId"),
        };
    }

    private static string? Optional(string? value, int max, string field, string label)
    {
        var text = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        return text is { Length: var n } && n > max
            ? throw new BusinessException(ErrorKind.Validation, "MSG03", $"{label} tối đa {max} ký tự.", field)
            : text;
    }

    private static BusinessException BadImage() =>
        new(ErrorKind.Validation, "MSG03", $"Ảnh phải là JPG, PNG hoặc WebP, tối đa {MaxImageBytes / 1024 / 1024} MB.", "image");

    private static BusinessException NotOccupied() =>
        new(ErrorKind.Forbidden, "ROOM_NOT_OCCUPIED", "Bạn chỉ chẩn đoán được thiết bị của phòng đang ở.", "roomId");

    [LoggerMessage(Level = LogLevel.Warning, Message = "AI service unavailable; a fallback diagnosis is stored.")]
    private static partial void LogAiUnavailable(ILogger logger, Exception exception);
}
