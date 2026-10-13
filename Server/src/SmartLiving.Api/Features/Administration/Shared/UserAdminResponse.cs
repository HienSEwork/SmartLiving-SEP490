using SmartLiving.Domain.Entities;

namespace SmartLiving.Api.Features.Administration;

/// <summary>FE-20 read model returned to clients.</summary>
public sealed record UserAdminResponse(Guid Id, string Email, string DisplayName, string? Phone, string Role, string Status, DateTime? LastLoginAt, DateTime CreatedAt);
