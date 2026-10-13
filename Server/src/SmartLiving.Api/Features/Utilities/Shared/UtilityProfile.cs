using AutoMapper;
using SmartLiving.Domain.Entities;

namespace SmartLiving.Api.Features.Utilities;

public sealed class UtilityProfile : Profile
{
    public UtilityProfile()
    {
        CreateMap<MeterReading, MeterReadingResponse>();
    }
}
