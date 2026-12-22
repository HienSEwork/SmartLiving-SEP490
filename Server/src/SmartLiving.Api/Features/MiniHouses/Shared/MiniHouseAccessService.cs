using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.MiniHouses;

/// <summary>Audit actions of Mini-Houses (BR-44): verification review (UC-95), deactivation (UC-14) and reactivation.</summary>
public static class MiniHouseAuditAction
{
    public const string VerificationApproved = "MINIHOUSE_VERIFICATION_APPROVED";
    public const string VerificationRejected = "MINIHOUSE_VERIFICATION_REJECTED";
    public const string Deactivated = "MINIHOUSE_DEACTIVATED";
    public const string Activated = "MINIHOUSE_ACTIVATED";
    /// <summary>The address of a Verified house changed, so it must be reviewed again (BR-11).</summary>
    public const string VerificationReset = "MINIHOUSE_VERIFICATION_RESET";
}

/// <summary>Data scope authorization and concurrency/conflict handling for Mini-Houses (FE-03).</summary>
public sealed class MiniHouseAccessService(
    IMiniHouseRepository miniHouseRepository,
    IUnitOfWork unitOfWork,
    IAuditLogRepository auditLogRepository,
    IHttpContextAccessor httpContextAccessor)
{
    private const int MaxCorrelationIdLength = 64;

    /// <summary>Adds an audit entry (BR-44) saved by <see cref="SaveAsync"/>, so it commits with the change.</summary>
    public Task AuditAsync(Guid actorId, string action, MiniHouse house, string? detail, DateTime now, CancellationToken cancellationToken)
    {
        var http = httpContextAccessor.HttpContext;
        var traceId = http?.TraceIdentifier;
        return auditLogRepository.AddAsync(new AuditLog(Guid.NewGuid(), actorId, action, nameof(MiniHouse), house.Id.ToString(), detail,
            http?.Connection.RemoteIpAddress?.ToString(),
            traceId is { Length: > MaxCorrelationIdLength } ? traceId[..MaxCorrelationIdLength] : traceId, now), cancellationToken);
    }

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

    /// <summary>
    /// The details are frozen too while Pending: the administrator must approve exactly what was submitted, and UpdatedAt is
    /// the submission time the review queue is ordered by (UC-95).
    /// </summary>
    public static void EnsureDetailsEditable(MiniHouse house)
    {
        if (house.VerificationStatus == VerificationStatus.Pending)
        {
            throw new BusinessException(
                ErrorKind.Conflict,
                "MINIHOUSE_UNDER_REVIEW",
                "Hồ sơ đang chờ quản trị viên duyệt nên không thể sửa thông tin nhà trọ.");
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
        catch (DbUpdateConcurrencyException)
        {
            // VerificationStatus is a concurrency token: someone else changed the verification meanwhile (UC-95).
            throw new BusinessException(
                ErrorKind.Conflict,
                "CONCURRENCY_CONFLICT",
                "Hồ sơ nhà trọ vừa được người khác xử lý. Vui lòng tải lại và thử lại.");
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 })
        {
            throw MiniHouseValidation.DuplicateName(duplicateName ?? "toà nhà");
        }
    }
}
