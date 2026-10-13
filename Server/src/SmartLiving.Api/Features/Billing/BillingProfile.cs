using AutoMapper;
using SmartLiving.Domain.Entities;

namespace SmartLiving.Api.Features.Billing;

public sealed class BillingProfile : Profile
{
    public BillingProfile()
    {
        CreateMap<Invoice, InvoiceResponse>();
    }
}
