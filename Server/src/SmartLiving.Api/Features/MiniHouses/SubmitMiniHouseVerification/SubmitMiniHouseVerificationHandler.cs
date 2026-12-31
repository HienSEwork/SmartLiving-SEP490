using AutoMapper;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.MiniHouses;

public sealed class SubmitMiniHouseVerificationHandler(
    MiniHouseAccessService access,
    IMiniHouseDocumentRepository documentRepository,
    IRoomRepository roomRepository,
    IMapper mapper,
    TimeProvider clock)
{
    public async Task<MiniHouseResponse> HandleAsync(
        Guid miniHouseId,
        Guid actorId,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        var house = await access.GetManagedHouseAsync(miniHouseId, actorId, isAdmin, cancellationToken);
        house.EnsureActive();

        if (house.VerificationStatus == VerificationStatus.Pending)
        {
            throw new BusinessException(
                ErrorKind.Conflict,
                "MINIHOUSE_ALREADY_PENDING",
                "Toà nhà đã được gửi phê duyệt trước đó và đang trong hàng đợi xét duyệt.");
        }

        if (house.VerificationStatus == VerificationStatus.Verified)
        {
            throw new BusinessException(
                ErrorKind.Conflict,
                "MINIHOUSE_ALREADY_VERIFIED",
                "Toà nhà này đã được xác thực thành công.");
        }

        // "Other" files only support the legal ones; alone they prove nothing the administrator can verify.
        if (!await documentRepository.AnyAsync(d => d.MiniHouseId == miniHouseId && d.Kind != MiniHouseDocumentKind.Other, cancellationToken))
        {
            throw new BusinessException(
                ErrorKind.Validation,
                "DOCUMENTS_REQUIRED",
                "Vui lòng tải lên ít nhất một tài liệu pháp lý (Giấy tờ sở hữu, Giấy phép kinh doanh hoặc PCCC) trước khi gửi duyệt.");
        }

        var now = clock.GetUtcNow().UtcDateTime;
        house.SubmitForVerification(now);

        await access.SaveAsync(cancellationToken);

        var counts = await roomRepository.CountByMiniHouseAsync([house.Id], cancellationToken);
        return mapper.ToResponse(house, counts);
    }
}
