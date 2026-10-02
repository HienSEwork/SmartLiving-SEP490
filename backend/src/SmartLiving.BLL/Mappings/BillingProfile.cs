using AutoMapper;
using SmartLiving.BLL.DTOs.Billing;
using SmartLiving.DAL.Models;

namespace SmartLiving.BLL.Mappings;

public sealed class BillingProfile : Profile
{
    public BillingProfile()
    {
        CreateMap<Invoice, InvoiceResponse>();
    }
}
