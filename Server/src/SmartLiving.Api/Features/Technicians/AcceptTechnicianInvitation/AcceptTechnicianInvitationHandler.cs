using SmartLiving.Api.Features.Notifications;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;
using SmartLiving.Infrastructure.Security;

namespace SmartLiving.Api.Features.Technicians;

/// <summary>The technician's own password; the token travels in the body.</summary>
public sealed record AcceptTechnicianInvitationRequest(string? Token, string? Password, string? ConfirmPassword);

/// <summary>The email of the new login, to sign in with.</summary>
public sealed record AcceptTechnicianInvitationResponse(string Email);

public sealed partial class AcceptTechnicianInvitationHandler(
    TechnicianInvitationService invitations,
    IUserRepository userRepository,
    IPasswordHasher passwordHasher,
    INotificationService notifications,
    TechnicianAuditService audit,
    IUnitOfWork unitOfWork,
    ILogger<AcceptTechnicianInvitationHandler> logger,
    TimeProvider clock)
{
    public const string AcceptedAction = "TECHNICIAN_INVITATION_ACCEPTED";

    /// <summary>
    /// Creates an active Technician login (the link proves the email), links it to the roster entry and closes the invitation,
    /// all in one save. The owner is notified afterwards.
    /// </summary>
    /// <exception cref="BusinessException">INVITATION_INVALID, MSG02 / PASSWORD_POLICY / PASSWORD_MISMATCH, EMAIL_IN_USE.</exception>
    public async Task<AcceptTechnicianInvitationResponse> HandleAsync(AcceptTechnicianInvitationRequest request,
        CancellationToken cancellationToken)
    {
        var (invitation, technician) = await invitations.GetUsableAsync(request.Token, cancellationToken);
        TechnicianRules.ValidateNewPassword(request.Password, request.ConfirmPassword);
        if (await userRepository.EmailExistsAsync(invitation.Email, cancellationToken))
        {
            throw new BusinessException(ErrorKind.Conflict, "EMAIL_IN_USE",
                "This email already has a SmartLiving account. Ask the owner to link that account instead.", "email");
        }

        var now = clock.GetUtcNow().UtcDateTime;
        var user = new User(Guid.NewGuid(), invitation.Email, technician.FullName, technician.Phone, UserRoles.Technician,
            passwordHasher.Hash(request.Password!), UserStatus.Active, now);
        await userRepository.AddAsync(user, cancellationToken);
        technician.LinkAccount(user.Id, now);
        invitation.Accept(user.Id, now);
        await audit.RecordAsync(AcceptedAction, technician, user.Id, $"{technician.FullName} ({invitation.Email})", cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        try
        {
            await notifications.NotifyAsync(technician.OwnerId, NotificationType.System, "Kỹ thuật viên đã tạo tài khoản",
                $"{technician.FullName} đã chấp nhận lời mời và có thể nhận việc sửa chữa.", nameof(Technician), technician.Id,
                cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogNotificationFailed(logger, exception, technician.Id);
        }
        return new AcceptTechnicianInvitationResponse(user.Email);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Notification about technician {TechnicianId} failed; the account was created.")]
    private static partial void LogNotificationFailed(ILogger logger, Exception exception, Guid technicianId);
}
