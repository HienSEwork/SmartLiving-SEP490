using AutoMapper;
using SmartLiving.BLL.DTOs.Utilities;
using SmartLiving.DAL.Models;

namespace SmartLiving.BLL.Mappings;

public sealed class UtilityProfile : Profile
{
    public UtilityProfile()
    {
        CreateMap<MeterReading, MeterReadingResponse>();
    }
}
