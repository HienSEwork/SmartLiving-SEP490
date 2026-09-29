namespace SmartLiving.BLL.DTOs.Maintenance;

/// <summary>FE-10 read model returned to clients.</summary>
public sealed record MaintenanceRequestResponse(Guid Id, string RequestNo, Guid RoomId, Guid ResidentId, string Category, string Title, string Priority, string Status, DateTime CreatedAt);
