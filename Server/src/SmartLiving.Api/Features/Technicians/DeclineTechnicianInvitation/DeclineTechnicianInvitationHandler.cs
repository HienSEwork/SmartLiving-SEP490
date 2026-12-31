using SmartLiving.Api.Common;
using SmartLiving.Api.Features.Notifications;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Api.Features.Technicians;

public sealed partial class DeclineTechnicianInvitationHandler(
    TechnicianInvitationService invitations,
    INotificationService notifications,
    TechnicianAuditService audit,
    IUnitOfWork unitOfWork,
    ILogger<DeclineTechnicianInvitationHandler> logger,
    TimeProvider clock)
{
    public const string DeclinedAction = "TECHNICIAN_INVITATION_DECLINED";

    /// <summary>
    /// The technician is never put on a roster against their will: declining closes the invitation and the owner is told, so
    /// they can invite someone else or ask again later.
    /// </summary>
    /// <exception cref="BusinessException">INVITATION_INVALID.</exception>
    public async Task HandleAsync(Actor actor, Guid id, CancellationToken cancellationToken)
    {
        var (invitation, existing, user) = await invitations.GetMineAsync(actor, id, cancellationToken);
        invitation.Decline(clock.GetUtcNow().UtcDateTime);
        var detail = $"{user.DisplayName} ({invitation.Email})";
        if (existing is not null)
        {
            await audit.RecordAsync(DeclinedAction, existing, user.Id, detail, cancellationToken);
        }
        else
        {
            await audit.RecordInvitationAsync(DeclinedAction, invitation, user.Id, detail, cancellationToken);
        }
        await unitOfWork.SaveChangesAsync(cancellationToken);

        try
        {
            await notifications.NotifyAsync(invitation.OwnerId, NotificationType.System, "Kỹ thuật viên đã từ chối lời mời",
                $"{user.DisplayName} ({invitation.Email}) đã từ chối tham gia đội kỹ thuật của bạn.",
                existing is null ? nameof(TechnicianInvitation) : nameof(Technician), existing?.Id ?? invitation.Id, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogNotificationFailed(logger, exception, invitation.Id);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Notification about technician invitation {InvitationId} failed; the invitation was declined.")]
    private static partial void LogNotificationFailed(ILogger logger, Exception exception, Guid invitationId);
}
