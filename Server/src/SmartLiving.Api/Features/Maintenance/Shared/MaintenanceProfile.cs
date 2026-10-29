using AutoMapper;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Maintenance;

public sealed class MaintenanceProfile : Profile
{
    public MaintenanceProfile()
    {
        CreateMap<MaintenanceRequestRow, MaintenanceRequestSummaryResponse>();
        CreateMap<MaintenanceRequestRow, MaintenanceHistoryItemResponse>();
        CreateMap<MaintenanceAttachment, MaintenanceAttachmentResponse>();
        CreateMap<AiDiagnosis, AiDiagnosisSummaryResponse>();
        CreateMap<MaintenanceAssignmentRow, MaintenanceAssignmentResponse>();
        CreateMap<MaintenanceAssessment, MaintenanceAssessmentResponse>();
        CreateMap<MaintenanceQuoteRow, MaintenanceQuoteResponse>();
        CreateMap<MaintenanceTaskRow, MaintenanceTaskSummaryResponse>();
        CreateMap<MaintenanceTaskRow, MaintenanceTaskLocationResponse>();
    }
}
