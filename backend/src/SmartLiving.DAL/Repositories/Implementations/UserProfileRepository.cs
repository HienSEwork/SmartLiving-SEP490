using SmartLiving.DAL.Context;
using SmartLiving.DAL.Models;
using SmartLiving.DAL.Repositories.Interfaces;

namespace SmartLiving.DAL.Repositories.Implementations;

public sealed class UserProfileRepository(SmartLivingDbContext context)
    : GenericRepository<UserProfile>(context), IUserProfileRepository
{
}
