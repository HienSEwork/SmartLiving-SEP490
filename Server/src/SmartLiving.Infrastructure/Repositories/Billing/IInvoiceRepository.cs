using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

/// <summary>FE-09 data access for <see cref="Invoice"/>.</summary>
public interface IInvoiceRepository : IGenericRepository<Invoice>
{
}
