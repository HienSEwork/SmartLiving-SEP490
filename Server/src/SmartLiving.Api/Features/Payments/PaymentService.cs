using AutoMapper;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Payments;

public sealed class PaymentService(IPaymentRepository paymentRepository, IMapper mapper) : IPaymentService
{
    public async Task<IReadOnlyList<PaymentResponse>> ListAsync(CancellationToken cancellationToken)
    {
        var entities = await paymentRepository.GetAllAsync(cancellationToken);
        return mapper.Map<List<PaymentResponse>>(entities);
    }

    public async Task<PaymentResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var entity = await paymentRepository.GetByIdAsync(id, cancellationToken)
            ?? throw BusinessException.NotFound("payment");
        return mapper.Map<PaymentResponse>(entity);
    }
}
