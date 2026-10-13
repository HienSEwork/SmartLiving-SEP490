namespace SmartLiving.Api.Features.Ai;

/// <summary>FE-21 read model returned to clients.</summary>
public sealed record AiDiagnosisResponse(Guid Id, Guid ResidentId, Guid RoomId, Guid? RequestId, string? EquipmentType, string? FaultLabel, decimal? Confidence, string? Guidance, DateTime CreatedAt);
