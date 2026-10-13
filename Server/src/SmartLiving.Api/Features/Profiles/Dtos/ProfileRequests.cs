using SmartLiving.Domain.Entities;

namespace SmartLiving.Api.Features.Profiles;

/// <summary>UC-08 Update Profile. Email and role are not editable here.</summary>
public sealed record UpdateProfileRequest(
    string? DisplayName,
    string? Phone,
    DateOnly? DateOfBirth,
    string? Gender,
    string? Address);

/// <summary>File received by the API layer (multipart) and handed to the BLL without ASP.NET types.</summary>
public sealed record FileUpload(Stream Content, string FileName, long Length);
