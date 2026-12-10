using SmartLiving.Domain.Entities;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Maintenance;

/// <summary>
/// Rules shared by the maintenance use cases (FE-10 … FE-13): data scope (BR-05), image validation and
/// Report 3 error messages.
/// </summary>
internal static class MaintenanceRules
{
    // Messages from Report 3 §5.3.
    public static string Msg02(string label) => $"The {label} field is required.";
    public const string Msg03 = "Invalid input. Please check again.";
    public const string Msg04 = "This record already exists.";

    /// <summary>Amounts in event notes and notices are written the Vietnamese way: 150.000 đ.</summary>
    public static readonly System.Globalization.CultureInfo Vietnamese = System.Globalization.CultureInfo.GetCultureInfo("vi-VN");

    public static string CostPartyText(string costParty) => costParty switch
    {
        CostParty.Owner => "Chủ nhà chịu",
        CostParty.Resident => "Cư dân chịu",
        _ => "Chia sẻ chi phí",
    };

    public const int MaxImages = 5;
    public const long MaxImageBytes = 5 * 1024 * 1024;

    public static bool IsOwnerOf(MaintenanceRequestScope scope, Actor actor) =>
        actor.Role == AppRoles.Owner && scope.OwnerId == actor.UserId;

    public static bool IsResidentOf(MaintenanceRequestScope scope, Actor actor) =>
        actor.Role == AppRoles.Resident && scope.ResidentUserId == actor.UserId;

    public static void ValidateImages(IReadOnlyList<UploadedFile> images, string field)
    {
        if (images.Count > MaxImages)
        {
            throw new BusinessException(ErrorKind.Validation, "MSG03", $"At most {MaxImages} images can be attached.", field);
        }
        foreach (var image in images)
        {
            if (image.Length is <= 0 or > MaxImageBytes)
            {
                throw new BusinessException(ErrorKind.Validation, "MSG03",
                    $"Each image must be a non-empty file of at most {MaxImageBytes / 1024 / 1024} MB.", field);
            }
            // The content decides: a document renamed to photo.jpg or sent with an image content type is not an image.
            if (image.DetectedType is null)
            {
                throw new BusinessException(ErrorKind.Validation, "MSG03",
                    $"\"{DisplayName(image.FileName)}\" is not a valid JPEG, PNG or WebP image. The file content is checked, so renaming another type of file does not make it an image.",
                    field);
            }
        }
    }

    /// <summary>The file name as shown in a message: no folders, at most 60 characters.</summary>
    private static string DisplayName(string fileName)
    {
        var name = Path.GetFileName(fileName);
        return name.Length > 60 ? name[..60] + "…" : name;
    }

    public static string Required(string? value, string field, string label, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new BusinessException(ErrorKind.Validation, "MSG02", Msg02(label), field);
        }
        var trimmed = value.Trim();
        return trimmed.Length > maxLength ? throw Invalid(field) : trimmed;
    }

    public static string? Optional(string? value, string field, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }
        var trimmed = value.Trim();
        return trimmed.Length > maxLength ? throw Invalid(field) : trimmed;
    }

    /// <summary>Case-insensitive match against <paramref name="allowed"/>, returning the canonical spelling.</summary>
    public static string? OneOf(string? value, IReadOnlyList<string> allowed, string field)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }
        return allowed.FirstOrDefault(a => string.Equals(a, value.Trim(), StringComparison.OrdinalIgnoreCase))
               ?? throw Invalid(field);
    }

    public static BusinessException Invalid(string field) => new(ErrorKind.Validation, "MSG03", Msg03, field);

    public static BusinessException InvalidStatus(string action, string status) =>
        new(ErrorKind.Conflict, "INVALID_STATUS", $"The request cannot be {action} while it is {status}.");

    /// <summary>Who pays (required): Owner, Resident or Shared.</summary>
    public static string CostPartyOf(string? value) =>
        OneOf(value, [CostParty.Owner, CostParty.Resident, CostParty.Shared], "costParty")
        ?? throw new BusinessException(ErrorKind.Validation, "MSG02", Msg02("cost responsibility"), "costParty");

    /// <summary>
    /// The resident's part of <paramref name="total"/>: nothing (Owner), all of it (Resident), or for Shared a part above
    /// zero and below the total.
    /// </summary>
    public static decimal ResidentPart(string costParty, decimal? residentShare, decimal total) => costParty switch
    {
        CostParty.Owner => 0m,
        CostParty.Resident => total,
        _ => residentShare is null
            ? throw new BusinessException(ErrorKind.Validation, "MSG02", Msg02("resident share"), "residentShare")
            : total <= 0 ? throw Invalid("laborCost")
            : residentShare is > 0 && residentShare < total ? residentShare.Value : throw Invalid("residentShare"),
    };

    /// <summary>
    /// BR-38 answer from the resident: <c>Agree</c> or <c>Disagree</c> (a reason is required). <paramref name="expectedShare"/>
    /// is the amount the resident saw; COST_CHANGED when the owner changed it meanwhile.
    /// </summary>
    public static (bool Agreed, string? Note) ResidentAnswer(string? decision, string? note, decimal? expectedShare, decimal currentShare)
    {
        var answer = OneOf(decision, ["Agree", "Disagree"], "decision")
                     ?? throw new BusinessException(ErrorKind.Validation, "MSG02", Msg02("decision"), "decision");
        var agreed = answer == "Agree";
        var text = Optional(note, "note", 300);
        if (!agreed && text is null)
        {
            throw new BusinessException(ErrorKind.Validation, "MSG02", Msg02("reason"), "note");
        }
        if (expectedShare is { } seen && seen != currentShare)
        {
            throw new BusinessException(ErrorKind.Conflict, "COST_CHANGED",
                "The amount was changed by the owner. Reload and check the new amount.");
        }
        return (agreed, text);
    }

    public static string Money(decimal amount) => string.Create(Vietnamese, $"{amount:#,0} đ");

    public static string PriorityText(string priority) => priority switch
    {
        MaintenancePriority.Urgent => "Khẩn cấp",
        MaintenancePriority.High => "Cao",
        MaintenancePriority.Low => "Thấp",
        _ => "Trung bình",
    };
}
