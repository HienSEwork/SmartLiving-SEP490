using SmartLiving.BLL.DTOs.LocalServices;

namespace SmartLiving.BLL.Services.Interfaces;

/// <summary>FE-18 business logic (owner: VinhLT).</summary>
public interface ILocalServiceService
{
    Task<IReadOnlyList<LocalServiceResponse>> ListAsync(CancellationToken cancellationToken);

    /// <exception cref="Exceptions.BusinessException">NOT_FOUND when the local service does not exist.</exception>
    Task<LocalServiceResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<LocalServiceResponse>> ListMineAsync(Guid userId, CancellationToken cancellationToken);
    Task<IReadOnlyList<LocalServiceResponse>> ListManagementAsync(CancellationToken cancellationToken);
    Task<LocalServiceResponse> CreateAsync(Guid userId, SaveLocalServiceRequest request, CancellationToken cancellationToken);
    Task<LocalServiceResponse> UpdateAsync(Guid userId, Guid id, SaveLocalServiceRequest request, CancellationToken cancellationToken);
    Task<LocalServiceResponse> SubmitAsync(Guid userId, Guid id, CancellationToken cancellationToken);
    Task<LocalServiceResponse> PublishAsync(Guid userId, Guid id, bool published, CancellationToken cancellationToken);
    Task<LocalServiceResponse> ReviewAsync(Guid id, Guid reviewerId, ReviewLocalServiceRequest request, CancellationToken cancellationToken);
    Task<IReadOnlyList<ServiceCategoryResponse>> CategoriesAsync(bool includeInactive, CancellationToken cancellationToken);
    Task<ServiceCategoryResponse> SaveCategoryAsync(Guid? id, SaveServiceCategoryRequest request, CancellationToken cancellationToken);
    Task DeleteCategoryAsync(Guid id, CancellationToken cancellationToken);
}
