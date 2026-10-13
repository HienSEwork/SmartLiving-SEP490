using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

/// <summary>FE-02 data access for <see cref="UserProfile"/>.</summary>
public interface IUserProfileRepository : IGenericRepository<UserProfile>
{
}
