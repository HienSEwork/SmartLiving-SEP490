using System.Net.Mail;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Technicians;

public sealed class AddTechnicianHandler(
    ITechnicianRepository technicianRepository,
    IUserRepository userRepository,
    TechnicianRosterService roster,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
{
    /// <exception cref="BusinessException">MSG02/MSG03 invalid input, MSG04 duplicate phone or account, TECHNICIAN_ROLE_REQUIRED, ACCOUNT_LOCKED.</exception>
    public async Task<TechnicianDetailResponse> HandleAsync(Actor actor, CreateTechnicianRequest request, CancellationToken cancellationToken)
    {
        var (fullName, phone, specialty) = TechnicianRules.ValidateInfo(request.FullName, request.Phone, request.Specialty);
        if (await technicianRepository.PhoneExistsAsync(actor.UserId, phone, null, cancellationToken))
        {
            throw TechnicianRules.DuplicatePhone();
        }

        Guid? userId = null;
        if (!string.IsNullOrWhiteSpace(request.UserEmail))
        {
            userId = (await GetLinkableUserAsync(request.UserEmail, cancellationToken)).Id;
        }

        var technician = new Technician(Guid.NewGuid(), actor.UserId, userId, fullName, phone, specialty, clock.GetUtcNow().UtcDateTime);
        await technicianRepository.AddAsync(technician, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await roster.GetDetailAsync(actor, technician.Id, cancellationToken);
    }

    /// <summary>BR-16: the account must exist, be usable and already hold the Technician role; one roster entry per account.</summary>
    private async Task<User> GetLinkableUserAsync(string email, CancellationToken cancellationToken)
    {
        var normalized = User.NormalizeEmail(email);
        if (normalized.Length > 254 || !MailAddress.TryCreate(normalized, out _))
        {
            throw TechnicianRules.Invalid("userEmail");
        }
        var user = await userRepository.GetByEmailAsync(normalized, cancellationToken);
        if (user is null)
        {
            throw BusinessException.NotFound("user account");
        }
        if (user.Role != UserRoles.Technician)
        {
            throw new BusinessException(ErrorKind.Validation, "TECHNICIAN_ROLE_REQUIRED",
                "The linked account does not have the Technician role. Ask an administrator to grant it first.", "userEmail");
        }
        if (user.Status == UserStatus.Locked)
        {
            throw new BusinessException(ErrorKind.Validation, "ACCOUNT_LOCKED", "The linked account is locked.", "userEmail");
        }
        if (await technicianRepository.AnyAsync(t => t.UserId == user.Id, cancellationToken))
        {
            throw new BusinessException(ErrorKind.Conflict, "MSG04", TechnicianRules.Msg04, "userEmail");
        }
        return user;
    }
}
