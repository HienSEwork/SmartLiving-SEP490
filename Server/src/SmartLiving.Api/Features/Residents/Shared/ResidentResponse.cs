namespace SmartLiving.Api.Features.Residents;

/// <summary>Whether the app account named by the owner can see the tenancy yet.</summary>
public static class AccountLinkStatus
{
    /// <summary>Waiting for the account holder to accept in the app.</summary>
    public const string Pending = "Pending";
    public const string Linked = "Linked";
}

/// <summary>
/// FE-05 resident with where they live now: the current stay (Assigned or Active occupancy) and the Active or Draft
/// contract they hold, both null when there is none.
/// </summary>
public sealed record ResidentResponse(
    Guid Id,
    Guid? UserId,
    string? AccountEmail,
    string FullName,
    string IdentityNo,
    string? Phone,
    string? Email,
    DateOnly? DateOfBirth,
    string? Gender,
    string? HometownAddress,
    string? EmergencyContactName,
    string? EmergencyContactPhone,
    string Status,
    Guid? CurrentRoomId,
    string? CurrentRoomCode,
    string? CurrentMiniHouseName,
    string? OccupancyStatus,
    string? ContractNo,
    string? ContractStatus,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    string? AccountLinkStatus = null);

/// <summary>UC-22 detail: the resident, their stays (occupancy history) and their contracts, newest first.</summary>
public sealed record ResidentDetailResponse(
    ResidentResponse Resident,
    IReadOnlyList<ResidentStayResponse> Stays,
    IReadOnlyList<ResidentContractResponse> Contracts);

public sealed record ResidentStayResponse(
    Guid OccupancyId, string RoomCode, string MiniHouseName, DateOnly CheckInDate, DateOnly? CheckOutDate,
    bool IsRepresentative, string Status);

public sealed record ResidentContractResponse(
    Guid ContractId, string ContractNo, string RoomCode, DateOnly StartDate, DateOnly EndDate, string Status);

/// <summary>UC-21 / UC-23 input. <see cref="AccountEmail"/> links an existing Resident account of the mobile app.</summary>
public sealed record SaveResidentRequest(
    string FullName,
    string IdentityNo,
    string? Phone = null,
    string? Email = null,
    DateOnly? DateOfBirth = null,
    string? Gender = null,
    string? HometownAddress = null,
    string? EmergencyContactName = null,
    string? EmergencyContactPhone = null,
    string? AccountEmail = null);
