using AutoMapper;
using SmartLiving.BLL.DTOs.Rooms;
using SmartLiving.BLL.Exceptions;
using SmartLiving.BLL.Services.Interfaces;
using SmartLiving.DAL.Repositories.Interfaces;

namespace SmartLiving.BLL.Services.Implementations;

public sealed class RoomService(IRoomRepository roomRepository, IMapper mapper) : IRoomService
{
    public async Task<IReadOnlyList<RoomResponse>> ListAsync(CancellationToken cancellationToken)
    {
        var entities = await roomRepository.GetAllAsync(cancellationToken);
        return mapper.Map<List<RoomResponse>>(entities);
    }

    public async Task<RoomResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var entity = await roomRepository.GetByIdAsync(id, cancellationToken)
            ?? throw BusinessException.NotFound("room");
        return mapper.Map<RoomResponse>(entity);
    }
}
