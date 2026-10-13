using SmartLiving.Domain.Entities;

namespace SmartLiving.Domain.Constants;

/// <summary>Role names as issued in the access token (<c>role</c> claim); use with <c>[Authorize(Roles = ...)]</c>.</summary>
public static class AppRoles
{
    public const string Admin = "ADMIN";
    public const string Owner = "OWNER";
    public const string Resident = "RESIDENT";
    public const string Technician = "TECHNICIAN";
    public const string Provider = "PROVIDER";

    public const string OwnerOrAdmin = Owner + "," + Admin;
}
