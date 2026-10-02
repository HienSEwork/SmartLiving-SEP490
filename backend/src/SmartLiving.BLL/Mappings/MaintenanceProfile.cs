using AutoMapper;
using SmartLiving.BLL.DTOs.Maintenance;
using SmartLiving.DAL.Models;

namespace SmartLiving.BLL.Mappings;

public sealed class MaintenanceProfile : Profile
{
    public MaintenanceProfile()
    {
        CreateMap<MaintenanceRequest, MaintenanceRequestResponse>();
    }
}
