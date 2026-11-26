using System.Security.Cryptography;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.ServiceProviders;

/// <summary>Optional reminder for the inviter, e.g. the business the code is meant for.</summary>
public sealed record CreateProviderInvitationRequest(string? Note);

/// <summary>An invitation code as its inviter sees it.</summary>
public sealed record ProviderInvitationResponse(Guid Id, string Code, string? Note, string Status, DateTime CreatedAt,
    DateTime ExpiresAt, DateTime? UsedAt, string? UsedByBusinessName);

/// <summary>
/// FE-17: an administrator, or an owner with a verified active Mini-House, issues a one-time code a local business needs to
/// create its provider profile. Owners are limited per 30 days and lose the right for a while when a station they invited
/// is suspended.
/// </summary>
public sealed class CreateProviderInvitationHandler(
    IGenericRepository<ProviderInvitation> invitations,
    IMiniHouseRepository miniHouses,
    IServiceProviderRepository providers,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
{
    public const int OwnerInvitationsPer30Days = 5;
    public static readonly TimeSpan Lifetime = TimeSpan.FromDays(14);
    public static readonly TimeSpan PenaltyAfterSuspension = TimeSpan.FromDays(90);
    private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    public async Task<ProviderInvitationResponse> HandleAsync(Actor actor, CreateProviderInvitationRequest request, CancellationToken cancellationToken)
    {
        var note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();
        if (note?.Length > 150) throw ServiceProviderRules.Invalid("note", "Ghi chú tối đa 150 ký tự.");
        var now = clock.GetUtcNow().UtcDateTime;
        if (actor.Role != AppRoles.Admin)
        {
            if (!await miniHouses.AnyAsync(h => h.OwnerId == actor.UserId && h.Status == ActiveStatus.Active
                    && h.VerificationStatus == VerificationStatus.Verified, cancellationToken))
                throw ServiceProviderRules.Conflict("Chỉ chủ trọ có Mini-House đã được xác minh mới được tạo mã mời nhà cung cấp.");
            var penaltyStart = now - PenaltyAfterSuspension;
            if (await providers.AnyAsync(p => p.InvitedBy == actor.UserId && p.Status == ProviderStatus.Suspended
                    && p.SuspendedAt > penaltyStart, cancellationToken))
                throw ServiceProviderRules.Conflict("Một trạm do bạn giới thiệu vừa bị đình chỉ nên bạn tạm thời không thể tạo mã mời mới.");
            var windowStart = now.AddDays(-30);
            if (await invitations.CountAsync(i => i.InvitedBy == actor.UserId && i.CreatedAt > windowStart, cancellationToken) >= OwnerInvitationsPer30Days)
                throw ServiceProviderRules.Conflict($"Mỗi chủ trọ chỉ được tạo tối đa {OwnerInvitationsPer30Days} mã mời trong 30 ngày.");
        }
        string code;
        do code = NewCode(); while (await invitations.AnyAsync(i => i.Code == code, cancellationToken));
        var invitation = new ProviderInvitation(Guid.NewGuid(), code, actor.UserId, note, now, Lifetime);
        await invitations.AddAsync(invitation, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new ProviderInvitationResponse(invitation.Id, invitation.Code, invitation.Note, invitation.Status,
            invitation.CreatedAt, invitation.ExpiresAt, null, null);
    }

    private static string NewCode() => string.Create(8, 0, (span, _) =>
    {
        for (var i = 0; i < span.Length; i++) span[i] = Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)];
    });
}
