using AutoMapper;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Administration;

public sealed class ListUsersHandler(IUserRepository userRepository, IMapper mapper)
{
    public async Task<IReadOnlyList<UserAdminResponse>> HandleAsync(CancellationToken cancellationToken)
    {
        var entities = await userRepository.GetAllAsync(cancellationToken);
        return mapper.Map<List<UserAdminResponse>>(entities);
    }
}
