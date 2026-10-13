using AutoMapper;
using SmartLiving.Domain.Entities;

namespace SmartLiving.Api.Features.Payments;

public sealed class PaymentProfile : Profile
{
    public PaymentProfile()
    {
        CreateMap<Payment, PaymentResponse>();
    }
}
