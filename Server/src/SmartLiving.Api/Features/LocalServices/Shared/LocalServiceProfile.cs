using AutoMapper;
using SmartLiving.Domain.Entities;

namespace SmartLiving.Api.Features.LocalServices;

public sealed class LocalServiceProfile : Profile
{
    public LocalServiceProfile()
    {
        CreateMap<LocalService, LocalServiceResponse>();
    }
}
