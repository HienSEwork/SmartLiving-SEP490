namespace SmartLiving.Api.Features.Residents;

/// <summary>
/// UC-21 input: the resident's details plus the room they move into. Residents are added by the owner when they
/// rent, so an active resident always has a room. A sign-in email is required (<see cref="AccountEmail"/>, or
/// <see cref="Email"/> when only that is given).
/// </summary>
public sealed record CreateResidentRequest(
    string FullName,
    string IdentityNo,
    Guid RoomId,
    DateOnly? CheckInDate,
    bool IsRepresentative = false,
    string? Phone = null,
    string? Email = null,
    DateOnly? DateOfBirth = null,
    string? Gender = null,
    string? HometownAddress = null,
    string? EmergencyContactName = null,
    string? EmergencyContactPhone = null,
    string? AccountEmail = null)
{
    public SaveResidentRequest Details => new(FullName, IdentityNo, Phone, Email, DateOfBirth, Gender, HometownAddress,
        EmergencyContactName, EmergencyContactPhone, string.IsNullOrWhiteSpace(AccountEmail) ? Email : AccountEmail);
}
