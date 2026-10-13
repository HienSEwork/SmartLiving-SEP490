using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Auth;

public sealed record VerifyEmailRequest(string Email, string Code);

public sealed class VerifyEmailHandler(IUserRepository userRepository, OtpService otp, IUnitOfWork unitOfWork, TimeProvider clock)
{
    public async Task HandleAsync(VerifyEmailRequest request, CancellationToken cancellationToken)
    {
        var email = AuthRules.ValidEmail(request.Email);
        var user = await userRepository.GetByEmailAsync(email, cancellationToken)
                   ?? throw AuthRules.OtpFailed();
        var code = await otp.CheckAsync(user, OtpPurpose.EmailVerification, request.Code, cancellationToken);

        var now = clock.GetUtcNow().UtcDateTime;
        code.Consume(now);
        user.MarkEmailVerified(now);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
