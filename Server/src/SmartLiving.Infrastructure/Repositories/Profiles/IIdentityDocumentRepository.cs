using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

/// <summary>FE-02 data access for <see cref="IdentityDocument"/>.</summary>
public interface IIdentityDocumentRepository : IGenericRepository<IdentityDocument>
{
}
