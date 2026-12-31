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
    string? AccountLinkStatus = null,
    IssuedAccountResponse? IssuedAccount = null,
    bool AwaitingFirstSignIn = false);

/// <summary>
/// The sign-in just created for a resident. Present only in the answer of the request that created it: the temporary
/// password cannot be read again.
/// </summary>
public sealed record IssuedAccountResponse(string Email, string TemporaryPassword, bool EmailSent);

/// <summary>UC-22 detail: the resident, their stays (occupancy history), contracts and everything that happened, newest first.</summary>
public sealed record ResidentDetailResponse(
    ResidentResponse Resident,
    IReadOnlyList<ResidentStayResponse> Stays,
    IReadOnlyList<ResidentContractResponse> Contracts,
    IReadOnlyList<ResidentEventResponse> Events);

/// <summary>One entry of the resident's history (<see cref="SmartLiving.Domain.Constants.ResidentHistory"/>).</summary>
public sealed record ResidentEventResponse(DateTime At, string Action, string? Detail, string? ActorName);

/// <summary>UC-23: the corrected sign-in email, or nothing to keep it.</summary>
public sealed record ReissueAccountRequest(string? Email = null);

public sealed record ResidentStayResponse(
    Guid OccupancyId, string RoomCode, string MiniHouseName, DateOnly CheckInDate, DateOnly? CheckOutDate,
    bool IsRepresentative, string Status);

public sealed record ResidentContractResponse(
    Guid ContractId, string ContractNo, string RoomCode, DateOnly StartDate, DateOnly EndDate, string Status);

/// <summary>
/// UC-21 / UC-23 input. <see cref="AccountEmail"/> is the resident's sign-in: a new email gets an account created, an
/// existing Resident account is asked to accept the link.
/// </summary>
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
