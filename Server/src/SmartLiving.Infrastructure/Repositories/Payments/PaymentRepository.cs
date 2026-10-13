using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

public sealed class PaymentRepository(SmartLivingDbContext context)
    : GenericRepository<Payment>(context), IPaymentRepository
{
}
