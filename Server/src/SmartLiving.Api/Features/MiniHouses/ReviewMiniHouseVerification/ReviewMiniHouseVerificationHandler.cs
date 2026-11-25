using AutoMapper;
using SmartLiving.Api.Features.Notifications;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.MiniHouses;

public sealed class ReviewMiniHouseVerificationHandler(
    MiniHouseAccessService access,
    IRoomRepository roomRepository,
    INotificationService notifications,
    IMapper mapper,
    TimeProvider clock)
{
    private const int MaxReasonLength = 300;

    public async Task<MiniHouseResponse> HandleAsync(
        Guid miniHouseId,
        Guid reviewerId,
        ReviewMiniHouseVerificationRequest request,
        CancellationToken cancellationToken)
    {
        var house = await access.GetManagedHouseAsync(miniHouseId, reviewerId, isAdmin: true, cancellationToken);
        if (house.VerificationStatus != VerificationStatus.Pending)
        {
            throw new BusinessException(
                ErrorKind.Conflict,
                "MINIHOUSE_NOT_PENDING",
                "Chỉ nhà trọ đang chờ duyệt mới có thể xét duyệt.");
        }

        var reason = request.Reason?.Trim();
        if (!request.Approved && (string.IsNullOrEmpty(reason) || reason.Length > MaxReasonLength))
        {
            throw new BusinessException(
                ErrorKind.Validation,
                "MSG03",
                $"Vui lòng nhập lý do từ chối, tối đa {MaxReasonLength} ký tự.",
                "reason");
        }

        var now = clock.GetUtcNow().UtcDateTime;
        if (request.Approved)
        {
            house.ApproveVerification(reviewerId, now);
        }
        else
        {
            house.RejectVerification(reviewerId, reason!, now);
        }

        // UC-95 / BR-44: the decision is audited in the same unit of work as the status change.
        await access.AuditAsync(
            reviewerId,
            request.Approved ? MiniHouseAuditAction.VerificationApproved : MiniHouseAuditAction.VerificationRejected,
            house,
            request.Approved ? house.Name : reason,
            now,
            cancellationToken);

        await notifications.EnqueueSystemAsync(
            house.OwnerId,
            request.Approved ? "Nhà trọ đã được duyệt" : "Hồ sơ nhà trọ bị từ chối",
            request.Approved
                ? $"Nhà trọ {house.Name} đã được xác minh."
                : $"Hồ sơ nhà trọ {house.Name} bị từ chối: {reason}. Vui lòng bổ sung tài liệu và gửi duyệt lại.",
            "MiniHouse",
            house.Id,
            cancellationToken);
        await access.SaveAsync(cancellationToken);

        var counts = await roomRepository.CountByMiniHouseAsync([house.Id], cancellationToken);
        return mapper.ToResponse(house, counts);
    }
}
