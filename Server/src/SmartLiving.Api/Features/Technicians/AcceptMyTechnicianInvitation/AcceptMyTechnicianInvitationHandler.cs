using SmartLiving.Api.Common;
using SmartLiving.Api.Features.Notifications;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Api.Features.Technicians;

/// <summary>Asked only when the account has no phone or specialty yet (for example a login created by an administrator).</summary>
public sealed record AcceptMyTechnicianInvitationRequest(string? Phone, string? Specialty);

/// <summary>The roster entry the technician now has with this owner, and their updated profile.</summary>
public sealed record AcceptMyTechnicianInvitationResponse(Guid TechnicianId, MyTechnicianProfileResponse Profile);

public sealed partial class AcceptMyTechnicianInvitationHandler(
    TechnicianInvitationService invitations,
    MyTechnicianProfileService profiles,
    INotificationService notifications,
    TechnicianAuditService audit,
    IUnitOfWork unitOfWork,
    ILogger<AcceptMyTechnicianInvitationHandler> logger,
    TimeProvider clock)
{
    /// <summary>Same audit action as accepting from the emailed link.</summary>
    public const string AcceptedAction = "TECHNICIAN_INVITATION_ACCEPTED";

    /// <summary>
    /// A technician who already has an account joins one more owner's roster with their own profile (name and phone of the
    /// account, the specialty they use for other owners). The entry is created and the invitation closed in one save; the owner
    /// is notified afterwards. Work for the other owners is not affected.
    /// </summary>
    /// <exception cref="BusinessException">
    /// INVITATION_INVALID, MSG02/MSG03 when a missing phone or specialty is not given, MSG04 when this owner already has the login.
    /// </exception>
    public async Task<AcceptMyTechnicianInvitationResponse> HandleAsync(Actor actor, Guid id, AcceptMyTechnicianInvitationRequest? request,
        CancellationToken cancellationToken)
    {
        var (invitation, existing, user) = await invitations.GetMineAsync(actor, id, cancellationToken);
        var profile = await invitations.ProfileOfAsync(user, request?.Phone, request?.Specialty, cancellationToken);
        var now = clock.GetUtcNow().UtcDateTime;
        var technician = await invitations.JoinAsync(invitation, existing, user, profile, now, cancellationToken);
        await audit.RecordAsync(AcceptedAction, technician, user.Id, $"{technician.FullName} ({invitation.Email})", cancellationToken);
        await TechnicianRules.SaveAsync(unitOfWork, cancellationToken);

        try
        {
            await notifications.NotifyAsync(technician.OwnerId, NotificationType.System, "Kỹ thuật viên đã chấp nhận lời mời",
                $"{technician.FullName} đã vào đội kỹ thuật của bạn và có thể nhận việc sửa chữa.", nameof(Technician), technician.Id,
                cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogNotificationFailed(logger, exception, technician.Id);
        }
        return new AcceptMyTechnicianInvitationResponse(technician.Id, await profiles.ReadAsync(actor, cancellationToken));
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Notification about technician {TechnicianId} failed; the invitation was accepted.")]
    private static partial void LogNotificationFailed(ILogger logger, Exception exception, Guid technicianId);
}
