using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Auth;

public sealed class GetCurrentUserHandler(IUserRepository userRepository, SessionService sessions)
{
    public async Task<AuthUserDto> HandleAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdAsync(userId, cancellationToken);
        if (user is null || !user.IsActive)
        {
            throw AuthRules.SessionInvalid();
        }
        return sessions.ToDto(user);
    }
}
