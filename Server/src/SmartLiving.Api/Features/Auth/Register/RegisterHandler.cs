using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;
using SmartLiving.Infrastructure.Security;

namespace SmartLiving.Api.Features.Auth;

public sealed class RegisterHandler(
    IUserRepository userRepository,
    IPasswordHasher passwordHasher,
    OtpService otp,
    AuthAuditService audit,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
{
    public async Task<RegisterResponse> HandleAsync(RegisterRequest request, CancellationToken cancellationToken)
    {
        var fullName = AuthRules.Required(request.FullName, "fullName", "full name");
        if (fullName.Length > 150)
        {
            throw AuthRules.Invalid("fullName");
        }
        var email = AuthRules.ValidEmail(request.Email);
        var phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim();
        if (phone is not null && !AuthRules.IsValidPhone(phone))
        {
            throw AuthRules.Invalid("phone");
        }
        AuthRules.ValidateNewPassword(request.Password, request.ConfirmPassword, "password");
        var role = string.IsNullOrWhiteSpace(request.Role) ? UserRoles.Resident : request.Role.Trim().ToUpperInvariant();
        if (!UserRoles.SelfRegistrable.Contains(role))
        {
            throw AuthRules.Invalid("role");
        }

        var now = clock.GetUtcNow().UtcDateTime;
        var existing = await userRepository.GetByEmailAsync(email, cancellationToken);
        if (existing is { Status: not UserStatus.Unverified })   // BR-01
        {
            throw new BusinessException(ErrorKind.Conflict, "MSG04", AuthRules.Msg04, "email");
        }

        var passwordHash = passwordHasher.Hash(request.Password);
        if (existing is not null)
        {
            // An abandoned sign-up: whoever proves they own the mailbox with the OTP takes the account over,
            // so the details can be replaced safely and the user is not stuck on "already exists".
            existing.ReplaceUnverifiedRegistration(fullName, phone, role, passwordHash, now);
            if (await otp.IsCoolingDownAsync(existing.Id, OtpPurpose.EmailVerification, now, cancellationToken))
            {
                await unitOfWork.SaveChangesAsync(cancellationToken);
                return new RegisterResponse(existing.Id, existing.Email, existing.Status, true);   // the previous code is still valid
            }
            return await IssueVerificationOtpAsync(existing, now, cancellationToken);
        }

        var user = new User(Guid.NewGuid(), email, fullName, phone, role, passwordHash, UserStatus.Unverified, now);
        await userRepository.AddAsync(user, cancellationToken);
        return await IssueVerificationOtpAsync(user, now, cancellationToken);
    }

    private async Task<RegisterResponse> IssueVerificationOtpAsync(User user, DateTime now, CancellationToken cancellationToken)
    {
        // Starts the resend cooldown of the address, so a resend from the Verify Email screen gets the right countdown.
        await otp.ClaimRequestSlotAsync(user.Email, OtpPurpose.EmailVerification, cancellationToken);
        var code = await otp.IssueAsync(user, OtpPurpose.EmailVerification, now, cancellationToken);
        await audit.RecordAsync(AuthAuditAction.Register, user.Id, $"Role {user.Role}", cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        var sent = await otp.TrySendAsync(user.Email, code, OtpPurpose.EmailVerification, cancellationToken);
        return new RegisterResponse(user.Id, user.Email, user.Status, sent);
    }
}
