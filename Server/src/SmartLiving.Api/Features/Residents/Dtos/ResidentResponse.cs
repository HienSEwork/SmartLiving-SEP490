namespace SmartLiving.Api.Features.Residents;

/// <summary>FE-05 read model returned to clients.</summary>
public sealed record ResidentResponse(Guid Id, Guid? UserId, string FullName, string IdentityNo, string? Phone, string? Email, DateOnly? DateOfBirth, string Status);
