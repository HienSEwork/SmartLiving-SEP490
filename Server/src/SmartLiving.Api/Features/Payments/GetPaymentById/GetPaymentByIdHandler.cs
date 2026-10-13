using AutoMapper;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Payments;

public sealed class GetPaymentByIdHandler(IPaymentRepository paymentRepository, IMapper mapper)
{
    public async Task<PaymentResponse> HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        var entity = await paymentRepository.GetByIdAsync(id, cancellationToken)
            ?? throw BusinessException.NotFound("payment");
        return mapper.Map<PaymentResponse>(entity);
    }
}
