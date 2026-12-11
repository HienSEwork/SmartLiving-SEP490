using SmartLiving.Api.Features.Notifications;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;
using SmartLiving.Infrastructure.Security;

namespace SmartLiving.Api.Features.Technicians;

/// <summary>The technician's own profile and password; the token travels in the body.</summary>
public sealed record AcceptTechnicianInvitationRequest(
    string? Token, string? FullName, string? Phone, string? Specialty, string? Password, string? ConfirmPassword);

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
    /// Creates an active Technician login with the name, phone and specialty the technician entered (the link proves the email),
    /// adds them to the owner's roster and closes the invitation, all in one save. The owner is notified afterwards.
    /// </summary>
    /// <exception cref="BusinessException">
    /// INVITATION_INVALID, MSG02/MSG03 invalid profile, PASSWORD_POLICY / PASSWORD_MISMATCH, EMAIL_IN_USE.
    /// </exception>
    public async Task<AcceptTechnicianInvitationResponse> HandleAsync(AcceptTechnicianInvitationRequest request,
        CancellationToken cancellationToken)
    {
        var (invitation, existing) = await invitations.GetUsableAsync(request.Token, cancellationToken);
        var (fullName, phone, specialty) = TechnicianRules.ValidateInfo(request.FullName, request.Phone, request.Specialty);
        TechnicianRules.ValidateNewPassword(request.Password, request.ConfirmPassword);
        if (await userRepository.EmailExistsAsync(invitation.Email, cancellationToken))
        {
            throw new BusinessException(ErrorKind.Conflict, "EMAIL_IN_USE",
                "This email already has a SmartLiving account. Sign in and accept the invitation from your account.", "email");
        }

        var now = clock.GetUtcNow().UtcDateTime;
        var user = new User(Guid.NewGuid(), invitation.Email, fullName, phone, UserRoles.Technician,
            passwordHasher.Hash(request.Password!), UserStatus.Active, now);
        await userRepository.AddAsync(user, cancellationToken);
        var technician = await invitations.JoinAsync(invitation, existing, user, new TechnicianDetails(fullName, phone, specialty), now,
            cancellationToken);
        await audit.RecordAsync(AcceptedAction, technician, user.Id, $"{technician.FullName} ({invitation.Email})", cancellationToken);
        await TechnicianRules.SaveAsync(unitOfWork, cancellationToken);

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
