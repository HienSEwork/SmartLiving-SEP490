namespace SmartLiving.Domain.Constants;

/// <summary>
/// What happened to a resident record over time: written to the append-only audit log under the record
/// (<see cref="EntityName"/> and the resident id) and shown to the owner as the resident's history (UC-22, BR-44).
/// </summary>
public static class ResidentHistory
{
    public const string EntityName = "Resident";

    public const string Added = "RESIDENT_ADDED";
    public const string Returned = "RESIDENT_RETURNED";
    public const string Removed = "RESIDENT_REMOVED";
    public const string AccountIssued = "RESIDENT_ACCOUNT_ISSUED";
    public const string AccountReissued = "RESIDENT_ACCOUNT_REISSUED";
    public const string LinkRequested = "RESIDENT_LINK_REQUESTED";
    public const string LinkAccepted = "RESIDENT_LINK_ACCEPTED";
    public const string LinkDeclined = "RESIDENT_LINK_DECLINED";
    public const string LinkRemoved = "RESIDENT_LINK_REMOVED";
}
