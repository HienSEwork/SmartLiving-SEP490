using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

public sealed class UserProfileRepository(SmartLivingDbContext context)
    : GenericRepository<UserProfile>(context), IUserProfileRepository
{
}
