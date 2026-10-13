using AutoMapper;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Payments;

public sealed class ListPaymentsHandler(IPaymentRepository paymentRepository, IMapper mapper)
{
    public async Task<IReadOnlyList<PaymentResponse>> HandleAsync(CancellationToken cancellationToken)
    {
        var entities = await paymentRepository.GetAllAsync(cancellationToken);
        return mapper.Map<List<PaymentResponse>>(entities);
    }
}
