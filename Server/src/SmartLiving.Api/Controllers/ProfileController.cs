using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Extensions;
using SmartLiving.BLL.Constants;
using SmartLiving.BLL.DTOs.Common;
using SmartLiving.BLL.DTOs.Profiles;
using SmartLiving.BLL.Services.Interfaces;

namespace SmartLiving.Api.Controllers;

/// <summary>FE-02 Profile of the signed-in user (UC-07 … UC-10, owner: AnNCH).</summary>
[ApiController]
[Route("api/v1/profile")]
[Authorize]
[Produces("application/json")]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
public sealed class ProfileController(IProfileService profileService) : ControllerBase
{
    private const long MaxUploadBytes = 6 * 1024 * 1024;   // the BLL applies the per-file limits (BR-08)

    /// <summary>UC-07 View Profile.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<ProfileResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await profileService.GetAsync(User.GetUserId(), cancellationToken)));

    /// <summary>UC-08 Update Profile.</summary>
    [HttpPut]
    [ProducesResponseType(typeof(ApiResponse<ProfileResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Update(UpdateProfileRequest request, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await profileService.UpdateAsync(User.GetUserId(), request, cancellationToken),
            "Your profile has been updated."));

    /// <summary>UC-09 Update Avatar (multipart field <c>file</c>: JPEG, PNG or WebP up to 2 MB).</summary>
    [HttpPut("avatar")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxUploadBytes)]
    [ProducesResponseType(typeof(ApiResponse<ProfileResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateAvatar(IFormFile? file, CancellationToken cancellationToken)
    {
        await using var content = file?.OpenReadStream() ?? Stream.Null;
        var upload = new FileUpload(content, file?.FileName ?? string.Empty, file?.Length ?? 0);
        return Ok(ApiResponse.Ok(await profileService.UpdateAvatarAsync(User.GetUserId(), upload, cancellationToken),
            "Your avatar has been updated."));
    }

    /// <summary>Uploaded avatar of the signed-in user.</summary>
    [HttpGet("avatar")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAvatar(CancellationToken cancellationToken)
    {
        var file = await profileService.GetAvatarAsync(User.GetUserId(), cancellationToken);
        return File(file.Content, file.ContentType);
    }

    /// <summary>Identity documents of the signed-in resident.</summary>
    [HttpGet("identity-documents")]
    [Authorize(Roles = AppRoles.Resident)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<IdentityDocumentResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListIdentityDocuments(CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await profileService.ListIdentityDocumentsAsync(User.GetUserId(), cancellationToken)));

    /// <summary>UC-10 Upload Identity Documents (multipart fields <c>docType</c>, <c>file</c>: JPEG, PNG or PDF up to 5 MB).</summary>
    [HttpPost("identity-documents")]
    [Authorize(Roles = AppRoles.Resident)]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxUploadBytes)]
    [ProducesResponseType(typeof(ApiResponse<IdentityDocumentResponse>), StatusCodes.Status201Created)]
    public async Task<IActionResult> UploadIdentityDocument([FromForm] string? docType, IFormFile? file, CancellationToken cancellationToken)
    {
        await using var content = file?.OpenReadStream() ?? Stream.Null;
        var upload = new FileUpload(content, file?.FileName ?? string.Empty, file?.Length ?? 0);
        var document = await profileService.UploadIdentityDocumentAsync(User.GetUserId(), docType, upload, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse.Ok(document, "Your identity document has been uploaded."));
    }

    /// <summary>File of one of the signed-in resident's identity documents (BR-09: owner only).</summary>
    [HttpGet("identity-documents/{id:guid}/file")]
    [Authorize(Roles = AppRoles.Resident)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetIdentityDocumentFile(Guid id, CancellationToken cancellationToken)
    {
        var file = await profileService.GetIdentityDocumentFileAsync(User.GetUserId(), id, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }
}
