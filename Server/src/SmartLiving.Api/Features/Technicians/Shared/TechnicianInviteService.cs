using Microsoft.EntityFrameworkCore;
using SmartLiving.Api.Common;
using SmartLiving.Api.Features.Notifications;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Email;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Technicians;

/// <summary>An invitation of the owner, as the roster page shows it.</summary>
public sealed record OwnerTechnicianInvitationResponse(
    Guid Id, string Email, Guid? TechnicianId, DateTime CreatedAt, DateTime ExpiresAt, bool Expired);

/// <summary>
/// <see cref="ExistingAccount"/>: the email already belongs to a technician account (possibly working for other owners), so the
/// technician accepts the invitation in the app after signing in; no email link is sent. <see cref="EmailSent"/>: the invitation
/// email to a new technician left; when false the owner can send it again.
/// </summary>
public sealed record InviteTechnicianResponse(OwnerTechnicianInvitationResponse Invitation, bool ExistingAccount, bool EmailSent);

/// <summary>
/// UC-65: the owner invites a technician by email. Sending again to the same email replaces the earlier invitation (a new link).
/// Nobody is put on a roster without agreeing: the roster entry is created when the technician accepts.
/// </summary>
public sealed partial class TechnicianInviteService(
    ITechnicianRepository technicianRepository,
    ITechnicianInvitationRepository invitationRepository,
    IUserRepository userRepository,
    IEmailSender emailSender,
    EmailOptions emailOptions,
    INotificationService notifications,
    TechnicianAuditService audit,
    IUnitOfWork unitOfWork,
    ILogger<TechnicianInviteService> logger,
    TimeProvider clock)
{
    public const string InvitedAction = "TECHNICIAN_INVITED";

    /// <param name="existing">An old roster entry still without a login that the invitation is for; null for a new technician.</param>
    /// <exception cref="BusinessException">
    /// MSG02/MSG03 invalid email, EMAIL_IN_USE (an account with another role), ACCOUNT_LOCKED, MSG04 (this technician is already
    /// in the owner's roster), TECHNICIAN_IN_ROSTER_INACTIVE (in the roster but stopped: reactivate instead).
    /// </exception>
    public async Task<InviteTechnicianResponse> InviteAsync(Actor actor, Technician? existing, string? email,
        CancellationToken cancellationToken)
    {
        var address = TechnicianRules.NormalizeEmail(email, "email");
        var now = clock.GetUtcNow().UtcDateTime;
        var owner = await userRepository.GetByIdAsync(actor.UserId, cancellationToken);
        var ownerName = owner?.DisplayName ?? "Chủ nhà";

        var account = await userRepository.GetByEmailAsync(address, cancellationToken);
        if (account is not null)
        {
            EnsureCanJoin(account);
            if (await technicianRepository.FindAsync(t => t.OwnerId == actor.UserId && t.UserId == account.Id, cancellationToken)
                is [var entry, ..])
            {
                // Already in the roster. A stopped entry is turned back on with "Kích hoạt lại", not with a new invitation.
                throw entry.IsActive
                    ? new BusinessException(ErrorKind.Conflict, "MSG04", TechnicianRules.Msg04, "email")
                    : new BusinessException(ErrorKind.Conflict, "TECHNICIAN_IN_ROSTER_INACTIVE",
                        "This technician is in your roster but inactive. Reactivate them instead of inviting again.", "email");
            }
            // The token is never sent: an existing account answers the invitation by id after signing in.
            var (_, sentToAccount) = await CreateAsync(actor, existing, account.Email, now, cancellationToken);
            try
            {
                await notifications.NotifyAsync(account.Id, NotificationType.System, "Lời mời tham gia đội kỹ thuật",
                    $"{ownerName} mời bạn vào đội kỹ thuật. Mở trang Công việc của tôi để chấp nhận hoặc từ chối.",
                    nameof(TechnicianInvitation), sentToAccount.Id, cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                LogNotificationFailed(logger, exception, sentToAccount.Id);
            }
            return new InviteTechnicianResponse(ToResponse(sentToAccount, now), ExistingAccount: true, EmailSent: false);
        }

        var (token, invitation) = await CreateAsync(actor, existing, address, now, cancellationToken);
        // The invitation is committed first; when the email cannot be sent the owner sends it again.
        var link = $"{emailOptions.AppBaseUrl.TrimEnd('/')}/technician-invite?token={Uri.EscapeDataString(token)}";
        var sent = true;
        try
        {
            await emailSender.SendTechnicianInvitationAsync(address, existing?.FullName ?? string.Empty, ownerName, link,
                invitation.ExpiresAt, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            sent = false;
            LogEmailFailed(logger, exception, invitation.Id);
        }
        return new InviteTechnicianResponse(ToResponse(invitation, now), ExistingAccount: false, EmailSent: sent);
    }

    public static OwnerTechnicianInvitationResponse ToResponse(TechnicianInvitation invitation, DateTime now) =>
        new(invitation.Id, invitation.Email, invitation.TechnicianId, invitation.CreatedAt, invitation.ExpiresAt, invitation.ExpiresAt <= now);

    private static void EnsureCanJoin(User account)
    {
        if (account.Role != UserRoles.Technician)
        {
            throw new BusinessException(ErrorKind.Conflict, "EMAIL_IN_USE",
                "This email already belongs to a SmartLiving account that is not a technician.", "email");
        }
        if (account.Status == UserStatus.Locked)
        {
            throw new BusinessException(ErrorKind.Validation, "ACCOUNT_LOCKED", "The account of this email is locked.", "email");
        }
    }

    /// <summary>
    /// Sending again replaces the earlier invitation to the same email (and the one of the same old entry); the "one pending
    /// invitation" indexes need them closed first.
    /// </summary>
    private async Task<(string Token, TechnicianInvitation Invitation)> CreateAsync(Actor actor, Technician? existing, string email,
        DateTime now, CancellationToken cancellationToken)
    {
        var (token, tokenHash) = InvitationTokens.Create();
        var invitation = new TechnicianInvitation(Guid.NewGuid(), actor.UserId, existing?.Id, email, tokenHash, actor.UserId, now,
            InvitationTokens.Lifetime);
        try
        {
            await unitOfWork.ExecuteInTransactionAsync(async ct =>
            {
                (await invitationRepository.GetPendingForOwnerEmailAsync(actor.UserId, email, ct))?.Revoke(now);
                if (existing is not null)
                {
                    (await invitationRepository.GetPendingForTechnicianAsync(existing.Id, ct))?.Revoke(now);
                }
                await unitOfWork.SaveChangesAsync(ct);
                await invitationRepository.AddAsync(invitation, ct);
                if (existing is not null)
                {
                    await audit.RecordAsync(InvitedAction, existing, actor.UserId, $"{existing.FullName} -> {email}", ct);
                }
                else
                {
                    await audit.RecordInvitationAsync(InvitedAction, invitation, actor.UserId, email, ct);
                }
            }, cancellationToken);
        }
        catch (DbUpdateException exception) when (TechnicianRules.IsDuplicate(exception))
        {
            // The owner sent the invitation twice at the same moment: the other request created the pending one.
            throw TechnicianRules.Duplicate(exception);
        }
        return (token, invitation);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Email of technician invitation {InvitationId} could not be sent; the invitation was kept.")]
    private static partial void LogEmailFailed(ILogger logger, Exception exception, Guid invitationId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Notification about technician invitation {InvitationId} failed; the invitation was kept.")]
    private static partial void LogNotificationFailed(ILogger logger, Exception exception, Guid invitationId);
}
