using AutoMapper;
using SmartLiving.Domain.Entities;

namespace SmartLiving.Api.Features.Contracts;

public sealed class ContractProfile : Profile
{
    public ContractProfile()
    {
        CreateMap<RentalContract, ContractResponse>();
    }
}
