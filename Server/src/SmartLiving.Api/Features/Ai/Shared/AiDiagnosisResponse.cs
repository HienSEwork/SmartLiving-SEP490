using SmartLiving.Domain.Entities;

namespace SmartLiving.Api.Features.Ai;

public sealed record AiDiagnosisResponse(
    Guid Id,
    Guid ResidentId,
    Guid RoomId,
    Guid? RequestId,
    string? EquipmentType,
    string? FaultLabel,
    decimal? Confidence,
    IReadOnlyList<string> Steps,
    bool NeedsTechnician,
    bool Fallback,
    DateTime CreatedAt)
{
    public const decimal MinConfidence = 0.6m;
    public const string FallbackModel = "fallback";

    public static AiDiagnosisResponse From(AiDiagnosis d)
    {
        var fallback = d.ModelVersion == FallbackModel;
        var steps = (d.Guidance ?? string.Empty).Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return new AiDiagnosisResponse(d.Id, d.ResidentId, d.RoomId, d.RequestId, d.EquipmentType, d.FaultLabel, d.Confidence,
            steps, d.RequiresTechnician || fallback || (d.Confidence ?? 0) < MinConfidence, fallback, d.CreatedAt);
    }
}
