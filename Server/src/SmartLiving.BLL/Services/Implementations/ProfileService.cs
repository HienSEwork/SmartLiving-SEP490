using System.Globalization;
using AutoMapper;
using SmartLiving.BLL.DTOs.Profiles;
using SmartLiving.BLL.Exceptions;
using SmartLiving.BLL.Integrations.Storage;
using SmartLiving.BLL.Mappings;
using SmartLiving.BLL.Services.Interfaces;
using SmartLiving.DAL.Models;
using SmartLiving.DAL.Repositories.Interfaces;

namespace SmartLiving.BLL.Services.Implementations;

public sealed class ProfileService(
    IUserRepository userRepository,
    IUserProfileRepository userProfileRepository,
    IIdentityDocumentRepository identityDocumentRepository,
    IFileStorage fileStorage,
    IUnitOfWork unitOfWork,
    TimeProvider clock,
    IMapper mapper) : IProfileService
{
    private const string Msg03 = "Invalid input. Please check again.";
    private const long MaxAvatarBytes = 2 * 1024 * 1024;
    private const long MaxIdentityDocumentBytes = 5 * 1024 * 1024;
    private const int MaxIdentityDocumentsPerUser = 10;
    private const int MinNameLength = 2;
    private const int MaxNameLength = 150;
    private const int MinAddressLength = 5;
    private const int MaxAddressLength = 300;
    private const int MinAge = 16;
    private const int MaxAge = 120;

    private static readonly HashSet<char> NameSymbols = [' ', '.', ',', '\'', '(', ')', '&', '-'];

    private static readonly FileKind Jpeg = new("image/jpeg", ".jpg");
    private static readonly FileKind Png = new("image/png", ".png");
    private static readonly FileKind Webp = new("image/webp", ".webp");
    private static readonly FileKind Pdf = new("application/pdf", ".pdf");

    private static readonly string[] Genders = [Gender.Male, Gender.Female, Gender.Other];
    private static readonly string[] DocTypes =
        [IdentityDocumentType.IdCard, IdentityDocumentType.Passport, IdentityDocumentType.StudentCard, IdentityDocumentType.Other];

    public async Task<ProfileResponse> GetAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdAsync(userId, cancellationToken)
            ?? throw BusinessException.NotFound("user");
        var profile = await userProfileRepository.GetByIdAsync(userId, cancellationToken);
        return mapper.Map<ProfileResponse>(new UserWithProfile(user, profile));
    }

    public async Task<ProfileResponse> UpdateAsync(Guid userId, UpdateProfileRequest request, CancellationToken cancellationToken)
    {
        if (request is null)
        {
            throw new BusinessException(ErrorKind.Validation, "MSG02", "The request body is required.");
        }
        var now = clock.GetUtcNow().UtcDateTime;
        var today = DateOnly.FromDateTime(now);

        // BR-07: display name 2-150 characters, letters required; digits and . , ' ( ) & - allowed (business names).
        var displayName = CollapseSpaces(request.DisplayName);
        if (string.IsNullOrEmpty(displayName))
        {
            throw new BusinessException(ErrorKind.Validation, "MSG02", "The display name field is required.", "displayName");
        }
        if (displayName.Length is < MinNameLength or > MaxNameLength)
        {
            throw Invalid("displayName", $"Display name must be {MinNameLength}-{MaxNameLength} characters.");
        }
        if (!displayName.All(c => char.IsLetterOrDigit(c) || char.GetUnicodeCategory(c) is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark || NameSymbols.Contains(c))
            || !displayName.Any(char.IsLetter))
        {
            throw Invalid("displayName", "Display name may only contain letters, digits, spaces and . , ' ( ) & -");
        }

        // BR-07: Vietnamese phone number, 0xxxxxxxxx or +84xxxxxxxxx (spaces, dots and dashes are ignored).
        var phone = NormalizePhone(request.Phone);
        if (phone is not null && !IsValidPhone(phone))
        {
            throw Invalid("phone", "Phone must be a Vietnamese number: 0 or +84 followed by 9 digits.");
        }

        if (request.DateOfBirth is { } dob)
        {
            if (dob > today)
            {
                throw Invalid("dateOfBirth", "Date of birth cannot be in the future.");
            }
            if (dob > today.AddYears(-MinAge) || dob < today.AddYears(-MaxAge))
            {
                throw Invalid("dateOfBirth", $"Age must be between {MinAge} and {MaxAge} years.");
            }
        }

        var gender = string.IsNullOrWhiteSpace(request.Gender) ? null
            : Genders.FirstOrDefault(g => string.Equals(g, request.Gender.Trim(), StringComparison.OrdinalIgnoreCase))
              ?? throw Invalid("gender", "Gender must be Male, Female or Other.");

        var address = CollapseSpaces(request.Address);
        if (string.IsNullOrEmpty(address))
        {
            address = null;
        }
        else if (address.Length is < MinAddressLength or > MaxAddressLength)
        {
            throw Invalid("address", $"Address must be {MinAddressLength}-{MaxAddressLength} characters.");
        }
        else if (address.Any(c => char.IsControl(c) || c is '<' or '>'))
        {
            throw Invalid("address", "Address contains characters that are not allowed.");
        }

        var user = await userRepository.GetByIdAsync(userId, cancellationToken)
            ?? throw BusinessException.NotFound("user");
        var profile = await GetOrCreateProfileAsync(userId, now, cancellationToken);
        user.UpdateContact(displayName, phone, now);
        profile.Update(profile.AvatarUrl, request.DateOfBirth, gender, address, now);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return mapper.Map<ProfileResponse>(new UserWithProfile(user, profile));
    }

    public async Task<ProfileResponse> UpdateAvatarAsync(Guid userId, FileUpload file, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdAsync(userId, cancellationToken)
            ?? throw BusinessException.NotFound("user");
        var (content, kind) = await ReadValidatedAsync(file, MaxAvatarBytes, [Jpeg, Png, Webp], "JPEG, PNG or WebP image up to 2 MB", cancellationToken);
        await using (content)
        {
            var now = clock.GetUtcNow().UtcDateTime;
            var path = await fileStorage.StorePrivateAsync(content, $"avatar{kind.Extension}", kind.ContentType, cancellationToken);
            var profile = await GetOrCreateProfileAsync(userId, now, cancellationToken);
            profile.Update(path, profile.DateOfBirth, profile.Gender, profile.Address, now);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return mapper.Map<ProfileResponse>(new UserWithProfile(user, profile));
        }
    }

    public async Task<StoredFile> GetAvatarAsync(Guid userId, CancellationToken cancellationToken)
    {
        var profile = await userProfileRepository.GetByIdAsync(userId, cancellationToken);
        if (profile?.AvatarUrl is not { Length: > 0 } path || path.Contains("://", StringComparison.Ordinal))
        {
            throw BusinessException.NotFound("avatar");
        }
        return await OpenAsync(path, "avatar", cancellationToken);
    }

    public async Task<IReadOnlyList<IdentityDocumentResponse>> ListIdentityDocumentsAsync(Guid userId, CancellationToken cancellationToken)
    {
        var documents = await identityDocumentRepository.FindAsync(d => d.UserId == userId, cancellationToken);
        return mapper.Map<List<IdentityDocumentResponse>>(documents.OrderByDescending(d => d.UploadedAt));
    }

    public async Task<IdentityDocumentResponse> UploadIdentityDocumentAsync(Guid userId, string? docType, FileUpload file, CancellationToken cancellationToken)
    {
        var type = string.IsNullOrWhiteSpace(docType)
            ? throw new BusinessException(ErrorKind.Validation, "MSG02", "The document type field is required.", "docType")
            : DocTypes.FirstOrDefault(t => string.Equals(t, docType.Trim(), StringComparison.OrdinalIgnoreCase))
              ?? throw Invalid("docType", "Document type must be IdCard, Passport, StudentCard or Other.");

        var user = await userRepository.GetByIdAsync(userId, cancellationToken)
            ?? throw BusinessException.NotFound("user");
        if (user.Role != UserRoles.Resident)
        {
            throw new BusinessException(ErrorKind.Forbidden, "MSG10", "You do not have permission to perform this action.");
        }
        if (await identityDocumentRepository.CountAsync(d => d.UserId == userId, cancellationToken) >= MaxIdentityDocumentsPerUser)
        {
            throw new BusinessException(ErrorKind.Conflict, "IDENTITY_DOCUMENT_LIMIT",
                $"You can upload at most {MaxIdentityDocumentsPerUser} identity documents.", "file");
        }

        var (content, kind) = await ReadValidatedAsync(file, MaxIdentityDocumentBytes, [Jpeg, Png, Pdf], "JPEG, PNG or PDF file up to 5 MB", cancellationToken);
        await using (content)
        {
            var now = clock.GetUtcNow().UtcDateTime;
            var path = await fileStorage.StorePrivateAsync(content, $"identity{kind.Extension}", kind.ContentType, cancellationToken);
            var document = new IdentityDocument(Guid.NewGuid(), userId, type, path, now);
            await identityDocumentRepository.AddAsync(document, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return mapper.Map<IdentityDocumentResponse>(document);
        }
    }

    public async Task<StoredFile> GetIdentityDocumentFileAsync(Guid userId, Guid documentId, CancellationToken cancellationToken)
    {
        var document = await identityDocumentRepository.GetByIdAsync(documentId, cancellationToken);
        if (document is null || document.UserId != userId)
        {
            throw BusinessException.NotFound("identity document");     // never reveal other users' documents
        }
        return await OpenAsync(document.FileUrl, "identity document", cancellationToken);
    }

    // ------------------------------------------------------------------ helpers

    private sealed record FileKind(string ContentType, string Extension);

    private async Task<UserProfile> GetOrCreateProfileAsync(Guid userId, DateTime now, CancellationToken cancellationToken)
    {
        var profile = await userProfileRepository.GetByIdAsync(userId, cancellationToken);
        if (profile is null)
        {
            profile = new UserProfile(userId, now);
            await userProfileRepository.AddAsync(profile, cancellationToken);
        }
        return profile;
    }

    private async Task<StoredFile> OpenAsync(string path, string what, CancellationToken cancellationToken)
    {
        var stream = await fileStorage.OpenReadAsync(path, cancellationToken) ?? throw BusinessException.NotFound(what);
        var kind = new[] { Jpeg, Png, Webp, Pdf }.FirstOrDefault(k => path.EndsWith(k.Extension, StringComparison.OrdinalIgnoreCase));
        return new StoredFile(stream, kind?.ContentType ?? "application/octet-stream", Path.GetFileName(path));
    }

    /// <summary>
    /// BR-08: the type is detected from the file content (the name and the client's content type are not trusted)
    /// and the size is checked on the bytes actually received.
    /// </summary>
    private static async Task<(MemoryStream Content, FileKind Kind)> ReadValidatedAsync(
        FileUpload? file, long maxBytes, FileKind[] allowed, string rule, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            throw new BusinessException(ErrorKind.Validation, "MSG02", "The file field is required.", "file");
        }
        if (file.Length > maxBytes)
        {
            throw Invalid("file", $"The file must be a {rule}.");
        }

        var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;
        while ((read = await file.Content.ReadAsync(chunk, cancellationToken)) > 0)
        {
            if (buffer.Length + read > maxBytes)
            {
                await buffer.DisposeAsync();
                throw Invalid("file", $"The file must be a {rule}.");
            }
            buffer.Write(chunk, 0, read);
        }

        var kind = Detect(buffer.GetBuffer().AsSpan(0, (int)buffer.Length));
        if (kind is null || !allowed.Contains(kind))
        {
            await buffer.DisposeAsync();
            throw Invalid("file", $"The file must be a {rule}.");
        }
        buffer.Position = 0;
        return (buffer, kind);
    }

    private static FileKind? Detect(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF)
        {
            return Jpeg;
        }
        if (bytes.Length >= 8 && bytes[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }))
        {
            return Png;
        }
        if (bytes.Length >= 12 && bytes[..4].SequenceEqual("RIFF"u8) && bytes[8..12].SequenceEqual("WEBP"u8))
        {
            return Webp;
        }
        if (bytes.Length >= 5 && bytes[..5].SequenceEqual("%PDF-"u8))
        {
            return Pdf;
        }
        return null;
    }

    /// <summary>0 + 9 digits, or +84 + 9 digits.</summary>
    private static bool IsValidPhone(string phone) =>
        (phone.Length == 10 && phone[0] == '0' && phone.All(char.IsAsciiDigit))
        || (phone.Length == 12 && phone.StartsWith("+84", StringComparison.Ordinal) && phone[3..].All(char.IsAsciiDigit));

    /// <summary>Trims and removes the separators people commonly type (spaces, dots, dashes); null when empty.</summary>
    private static string? NormalizePhone(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
        {
            return null;
        }
        return string.Concat(phone.Where(c => c is not (' ' or '.' or '-')));
    }

    /// <summary>Trims and collapses runs of whitespace into one space; null stays null.</summary>
    private static string? CollapseSpaces(string? value) =>
        value is null ? null : string.Join(' ', value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    private static BusinessException Invalid(string field, string message = Msg03) =>
        new(ErrorKind.Validation, "MSG03", message, field);
}
