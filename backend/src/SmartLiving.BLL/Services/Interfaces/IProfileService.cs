using SmartLiving.BLL.DTOs.Profiles;

namespace SmartLiving.BLL.Services.Interfaces;

/// <summary>FE-02 Profile business logic (owner: LocTT).</summary>
public interface IProfileService
{
    /// <exception cref="Exceptions.BusinessException">NOT_FOUND when the user does not exist.</exception>
    Task<ProfileResponse> GetAsync(Guid userId, CancellationToken cancellationToken);
}
