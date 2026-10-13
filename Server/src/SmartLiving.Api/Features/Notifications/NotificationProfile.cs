using AutoMapper;
using SmartLiving.Domain.Entities;

namespace SmartLiving.Api.Features.Notifications;

public sealed class NotificationProfile : Profile
{
    public NotificationProfile()
    {
        CreateMap<AppNotification, NotificationResponse>();
    }
}
