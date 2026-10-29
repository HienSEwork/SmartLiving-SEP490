namespace SmartLiving.Api.Features.Contracts;

/// <summary>UC-103 filters; <see cref="Search"/> matches the contract number, room code or resident name.</summary>
public sealed record ListContractsQuery(
    string? Status = null,
    Guid? MiniHouseId = null,
    Guid? RoomId = null,
    Guid? ResidentId = null,
    string? Search = null);
