using AutoMapper;
using SmartLiving.Api.Features.Notifications;
using SmartLiving.Domain.Constants;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;
using ServiceProvider = SmartLiving.Domain.Entities.ServiceProvider;

namespace SmartLiving.Api.Features.ServiceProviders;

/// <summary>Provider's own profile, deactivation and administrator notifications shared by the FE-17 use cases.</summary>
public sealed class ServiceProviderAccessService(
    IServiceProviderRepository serviceProviderRepository,
    IUserRepository users,
    INotificationService notifications,
    IUnitOfWork unitOfWork,
    IMapper mapper,
    TimeProvider clock)
{
    /// <summary>The signed-in provider's profile (tracked); NOT_FOUND when they have none.</summary>
    public async Task<ServiceProvider> GetMineAsync(Guid userId, CancellationToken cancellationToken)
    {
        var matches = await serviceProviderRepository.FindAsync(p => p.UserId == userId, cancellationToken);
        if (matches.Count == 0) throw BusinessException.NotFound("service provider profile");
        return await serviceProviderRepository.GetByIdAsync(matches[0].Id, cancellationToken)
            ?? throw BusinessException.NotFound("service provider profile");
    }

    /// <summary>Hides the profile and its services from residents; idempotent.</summary>
    public async Task<ServiceProviderResponse> DeactivateAsync(Guid id, CancellationToken cancellationToken)
    {
        var entity = await serviceProviderRepository.GetByIdAsync(id, cancellationToken)
            ?? throw BusinessException.NotFound("service provider");
        if (entity.Status != ProviderStatus.Suspended)
        {
            entity.Deactivate(clock.GetUtcNow().UtcDateTime);
            await notifications.EnqueueSystemAsync(entity.UserId, "Hồ sơ doanh nghiệp ngừng hoạt động",
                $"Hồ sơ {entity.BusinessName} đã ngừng hoạt động. Hồ sơ và dịch vụ không còn hiển thị công khai.",
                "ServiceProvider", entity.Id, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        return mapper.Map<ServiceProviderResponse>(entity);
    }

    /// <summary>Queues a review request for every active administrator (committed by the caller).</summary>
    public async Task NotifyAdminsAsync(ServiceProvider entity, CancellationToken cancellationToken)
    {
        var admins = await users.FindAsync(user => user.Role == AppRoles.Admin && user.Status == UserStatus.Active, cancellationToken);
        foreach (var admin in admins)
            await notifications.EnqueueSystemAsync(admin.Id, "Hồ sơ nhà cung cấp chờ duyệt",
                $"Hồ sơ {entity.BusinessName} đang chờ xét duyệt.", "ServiceProvider", entity.Id, cancellationToken);
    }
}
