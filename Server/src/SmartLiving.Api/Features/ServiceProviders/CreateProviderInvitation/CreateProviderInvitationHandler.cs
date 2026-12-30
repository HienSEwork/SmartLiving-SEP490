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
/// FE-17: an administrator issues a one-time code that records who referred a provider when it creates its profile.
/// Owners manage only their own houses and do not invite providers.
/// </summary>
public sealed class CreateProviderInvitationHandler(
    IGenericRepository<ProviderInvitation> invitations,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromDays(14);
    private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    public async Task<ProviderInvitationResponse> HandleAsync(Actor actor, CreateProviderInvitationRequest request, CancellationToken cancellationToken)
    {
        var note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();
        if (note?.Length > 150) throw ServiceProviderRules.Invalid("note", "Ghi chú tối đa 150 ký tự.");
        var now = clock.GetUtcNow().UtcDateTime;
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
