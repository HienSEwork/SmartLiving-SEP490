using AutoMapper;
using SmartLiving.BLL.DTOs.Administration;
using SmartLiving.BLL.Exceptions;
using SmartLiving.BLL.Services.Interfaces;
using SmartLiving.DAL.Repositories.Interfaces;

namespace SmartLiving.BLL.Services.Implementations;

public sealed class AdministrationService(IUserRepository userRepository, IMapper mapper) : IAdministrationService
{
    public async Task<IReadOnlyList<UserAdminResponse>> ListAsync(CancellationToken cancellationToken)
    {
        var entities = await userRepository.GetAllAsync(cancellationToken);
        return mapper.Map<List<UserAdminResponse>>(entities);
    }

    public async Task<UserAdminResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var entity = await userRepository.GetByIdAsync(id, cancellationToken)
            ?? throw BusinessException.NotFound("user");
        return mapper.Map<UserAdminResponse>(entity);
    }
}
