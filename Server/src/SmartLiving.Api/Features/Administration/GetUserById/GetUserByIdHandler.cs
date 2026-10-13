using AutoMapper;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Administration;

public sealed class GetUserByIdHandler(IUserRepository userRepository, IMapper mapper)
{
    public async Task<UserAdminResponse> HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        var entity = await userRepository.GetByIdAsync(id, cancellationToken)
            ?? throw BusinessException.NotFound("user");
        return mapper.Map<UserAdminResponse>(entity);
    }
}
