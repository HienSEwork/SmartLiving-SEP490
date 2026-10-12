using SmartLiving.BLL.DTOs.Profiles;

namespace SmartLiving.BLL.Services.Interfaces;

/// <summary>FE-02 Profile business logic (owner: AnNCH). Every operation acts on the signed-in user only (BR-05).</summary>
public interface IProfileService
{
    /// <summary>UC-07 View Profile.</summary>
    /// <exception cref="Exceptions.BusinessException">NOT_FOUND when the user does not exist.</exception>
    Task<ProfileResponse> GetAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>UC-08 Update Profile.</summary>
    /// <exception cref="Exceptions.BusinessException">MSG02 / MSG03 when a field is missing or invalid (BR-07).</exception>
    Task<ProfileResponse> UpdateAsync(Guid userId, UpdateProfileRequest request, CancellationToken cancellationToken);

    /// <summary>UC-09 Update Avatar: JPEG, PNG or WebP up to 2 MB (BR-08).</summary>
    Task<ProfileResponse> UpdateAvatarAsync(Guid userId, FileUpload file, CancellationToken cancellationToken);

    /// <summary>Uploaded avatar of the user.</summary>
    /// <exception cref="Exceptions.BusinessException">NOT_FOUND when no avatar file is stored.</exception>
    Task<StoredFile> GetAvatarAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Identity documents of the signed-in resident, newest first.</summary>
    Task<IReadOnlyList<IdentityDocumentResponse>> ListIdentityDocumentsAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>UC-10 Upload Identity Documents: JPEG, PNG or PDF up to 5 MB, residents only (BR-08, BR-09).</summary>
    Task<IdentityDocumentResponse> UploadIdentityDocumentAsync(Guid userId, string? docType, FileUpload file, CancellationToken cancellationToken);

    /// <summary>File of an identity document; only its owner can read it (BR-09).</summary>
    /// <exception cref="Exceptions.BusinessException">NOT_FOUND when the document is not the user's or the file is gone.</exception>
    Task<StoredFile> GetIdentityDocumentFileAsync(Guid userId, Guid documentId, CancellationToken cancellationToken);
}
