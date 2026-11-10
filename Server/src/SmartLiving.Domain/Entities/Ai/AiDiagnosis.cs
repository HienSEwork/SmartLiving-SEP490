namespace SmartLiving.Domain.Entities;

/// <summary>AI fault diagnosis for an equipment image; advisory only (FE-21, BR-45).</summary>
public sealed class AiDiagnosis
{
    public Guid Id { get; private set; }
    public Guid ResidentId { get; private set; }
    public Guid RoomId { get; private set; }
    public Guid? RequestId { get; private set; }
    public string ImageUrl { get; private set; } = string.Empty;
    public string? EquipmentType { get; private set; }
    public string? FaultLabel { get; private set; }
    public decimal? Confidence { get; private set; }
    public string? Guidance { get; private set; }
    public string ModelVersion { get; private set; } = string.Empty;
    public bool RequiresTechnician { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private AiDiagnosis() { }

    public AiDiagnosis(Guid id, Guid residentId, Guid roomId, string imageUrl, string? equipmentType, DateTime now)
    {
        Id = id; ResidentId = residentId; RoomId = roomId; ImageUrl = imageUrl; EquipmentType = equipmentType; CreatedAt = now;
    }

    public void RecordResult(string? faultLabel, decimal? confidence, string? guidance, string modelVersion, bool requiresTechnician)
    {
        FaultLabel = faultLabel; Confidence = confidence; Guidance = guidance; ModelVersion = modelVersion;
        RequiresTechnician = requiresTechnician;
    }

    /// <summary>The resident turned the diagnosis into a maintenance request.</summary>
    public void LinkRequest(Guid requestId) => RequestId = requestId;
}
