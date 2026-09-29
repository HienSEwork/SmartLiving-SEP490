using AutoMapper;
using SmartLiving.BLL.DTOs.Contracts;
using SmartLiving.DAL.Models;

namespace SmartLiving.BLL.Mappings;

public sealed class ContractProfile : Profile
{
    public ContractProfile()
    {
        CreateMap<RentalContract, ContractResponse>();
    }
}
