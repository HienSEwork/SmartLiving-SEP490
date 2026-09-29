using AutoMapper;
using SmartLiving.BLL.DTOs.Payments;
using SmartLiving.DAL.Models;

namespace SmartLiving.BLL.Mappings;

public sealed class PaymentProfile : Profile
{
    public PaymentProfile()
    {
        CreateMap<Payment, PaymentResponse>();
    }
}
