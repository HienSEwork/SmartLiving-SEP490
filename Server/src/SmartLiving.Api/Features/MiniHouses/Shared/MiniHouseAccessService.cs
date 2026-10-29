using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.MiniHouses;

/// <summary>Data scope authorization and concurrency/conflict handling for Mini-Houses (FE-03).</summary>
public sealed class MiniHouseAccessService(IMiniHouseRepository miniHouseRepository, IUnitOfWork unitOfWork)
{
    public async Task<MiniHouse> GetManagedHouseAsync(Guid id, Guid actorId, bool isAdmin, CancellationToken cancellationToken)
    {
        var house = await miniHouseRepository.GetByIdAsync(id, cancellationToken)
            ?? throw BusinessException.NotFound("Mini-House");

        if (!isAdmin && house.OwnerId != actorId)
        {
            throw new BusinessException(ErrorKind.Forbidden, "MINIHOUSE_ACCESS_DENIED", "Bạn không có quyền quản lý toà nhà này.");
        }

        return house;
    }

    /// <summary>Legal documents are frozen while an administrator reviews them (verification Pending).</summary>
    public static void EnsureDocumentsEditable(MiniHouse house)
    {
        if (house.VerificationStatus == VerificationStatus.Pending)
        {
            throw new BusinessException(
                ErrorKind.Conflict,
                "MINIHOUSE_UNDER_REVIEW",
                "Hồ sơ đang chờ quản trị viên duyệt nên không thể thêm hoặc xoá tài liệu.");
        }
    }

    public async Task EnsureUniqueNameAsync(Guid ownerId, string name, Guid? excludeId, CancellationToken cancellationToken)
    {
        if (await miniHouseRepository.ExistsNameForOwnerAsync(ownerId, name, excludeId, cancellationToken))
        {
            throw MiniHouseValidation.DuplicateName(name);
        }
    }

    public async Task SaveAsync(CancellationToken cancellationToken, string? duplicateName = null)
    {
        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 })
        {
            throw MiniHouseValidation.DuplicateName(duplicateName ?? "toà nhà");
        }
    }
}
