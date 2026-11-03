using SmartLiving.Api.Common;
using SmartLiving.Api.Features.Notifications;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Email;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Technicians;

/// <summary>FE-14: the owner invites a technician of their roster to create their own login.</summary>
public sealed record InviteTechnicianRequest(string? Email);

/// <summary>
/// <see cref="Linked"/>: the email already belonged to a technician account not used by any roster, so it was linked at once and no
/// email was sent. <see cref="EmailSent"/>: the invitation email left; when false the owner can send it again.
/// </summary>
public sealed record InviteTechnicianResponse(TechnicianDetailResponse Technician, bool Linked, bool EmailSent);

public sealed partial class InviteTechnicianHandler(
    ITechnicianRepository technicianRepository,
    ITechnicianInvitationRepository invitationRepository,
    IUserRepository userRepository,
    IEmailSender emailSender,
    EmailOptions emailOptions,
    INotificationService notifications,
    TechnicianRosterService roster,
    TechnicianAuditService audit,
    IUnitOfWork unitOfWork,
    ILogger<InviteTechnicianHandler> logger,
    TimeProvider clock)
{
    public const string InvitedAction = "TECHNICIAN_INVITED";
    public const string LinkedAction = "TECHNICIAN_ACCOUNT_LINKED";

    /// <exception cref="BusinessException">
    /// NOT_FOUND outside the owner's roster, TECHNICIAN_INACTIVE, TECHNICIAN_ALREADY_LINKED, MSG02/MSG03 invalid email,
    /// EMAIL_IN_USE (an account with another role), ACCOUNT_LOCKED, MSG04 (technician account already in a roster).
    /// </exception>
    public async Task<InviteTechnicianResponse> HandleAsync(Actor actor, Guid id, InviteTechnicianRequest request,
        CancellationToken cancellationToken)
    {
        var technician = await roster.GetOwnedAsync(actor, id, cancellationToken);
        if (!technician.IsActive)
        {
            throw new BusinessException(ErrorKind.Conflict, "TECHNICIAN_INACTIVE", "Reactivate the technician before inviting them.");
        }
        if (technician.UserId is not null)
        {
            throw new BusinessException(ErrorKind.Conflict, "TECHNICIAN_ALREADY_LINKED", "This technician already has a SmartLiving account.");
        }
        var email = TechnicianRules.NormalizeEmail(request.Email, "email");
        var now = clock.GetUtcNow().UtcDateTime;

        // US-065: an existing technician account is linked directly instead of being invited again.
        var existing = await userRepository.GetByEmailAsync(email, cancellationToken);
        if (existing is not null)
        {
            await LinkExistingAccountAsync(actor, technician, existing, now, cancellationToken);
            return new InviteTechnicianResponse(await roster.GetDetailAsync(actor, id, cancellationToken), Linked: true, EmailSent: false);
        }

        var (token, tokenHash) = InvitationTokens.Create();
        var invitation = new TechnicianInvitation(Guid.NewGuid(), technician.Id, email, tokenHash, actor.UserId, now, InvitationTokens.Lifetime);
        await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            // Sending again replaces the earlier link; the "one pending invitation per technician" index needs it closed first.
            var previous = await invitationRepository.GetPendingForTechnicianAsync(technician.Id, ct);
            if (previous is not null)
            {
                previous.Revoke(now);
                await unitOfWork.SaveChangesAsync(ct);
            }
            await invitationRepository.AddAsync(invitation, ct);
            await audit.RecordAsync(InvitedAction, technician, actor.UserId, $"{technician.FullName} -> {email}", ct);
        }, cancellationToken);

        // The invitation is committed first; when the email cannot be sent the owner sends it again.
        var owner = await userRepository.GetByIdAsync(actor.UserId, cancellationToken);
        var link = $"{emailOptions.AppBaseUrl.TrimEnd('/')}/technician-invite?token={Uri.EscapeDataString(token)}";
        var sent = true;
        try
        {
            await emailSender.SendTechnicianInvitationAsync(email, technician.FullName, owner?.DisplayName ?? "Chủ nhà", link,
                invitation.ExpiresAt, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            sent = false;
            LogEmailFailed(logger, exception, technician.Id);
        }
        return new InviteTechnicianResponse(await roster.GetDetailAsync(actor, id, cancellationToken), Linked: false, EmailSent: sent);
    }

    private async Task LinkExistingAccountAsync(Actor actor, Technician technician, User user, DateTime now, CancellationToken cancellationToken)
    {
        if (user.Role != UserRoles.Technician)
        {
            throw new BusinessException(ErrorKind.Conflict, "EMAIL_IN_USE",
                "This email already belongs to a SmartLiving account that is not a technician.", "email");
        }
        if (user.Status == UserStatus.Locked)
        {
            throw new BusinessException(ErrorKind.Validation, "ACCOUNT_LOCKED", "The account of this email is locked.", "email");
        }
        if (await technicianRepository.AnyAsync(t => t.UserId == user.Id, cancellationToken))
        {
            throw new BusinessException(ErrorKind.Conflict, "MSG04", TechnicianRules.Msg04, "email");
        }

        technician.LinkAccount(user.Id, now);
        (await invitationRepository.GetPendingForTechnicianAsync(technician.Id, cancellationToken))?.Revoke(now);
        await audit.RecordAsync(LinkedAction, technician, actor.UserId, $"{technician.FullName} -> {user.Email}", cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        try
        {
            await notifications.NotifyAsync(user.Id, NotificationType.System, "Bạn đã được thêm vào đội kỹ thuật",
                $"Tài khoản của bạn được liên kết với kỹ thuật viên \"{technician.FullName}\" và có thể nhận việc sửa chữa.",
                nameof(Technician), technician.Id, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogNotificationFailed(logger, exception, technician.Id);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Invitation email for technician {TechnicianId} could not be sent; the invitation was kept.")]
    private static partial void LogEmailFailed(ILogger logger, Exception exception, Guid technicianId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Notification about technician {TechnicianId} failed; the change itself was committed.")]
    private static partial void LogNotificationFailed(ILogger logger, Exception exception, Guid technicianId);
}
