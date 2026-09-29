namespace SmartLiving.BLL.DTOs.Technicians;

/// <summary>FE-14 read model returned to clients.</summary>
public sealed record TechnicianResponse(Guid Id, string FullName, string Phone, string Specialty, decimal? Rating, string Availability, string Status);
