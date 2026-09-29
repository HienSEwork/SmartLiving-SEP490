using AutoMapper;
using SmartLiving.BLL.DTOs.Notifications;
using SmartLiving.DAL.Models;

namespace SmartLiving.BLL.Mappings;

public sealed class NotificationProfile : Profile
{
    public NotificationProfile()
    {
        CreateMap<AppNotification, NotificationResponse>();
    }
}
