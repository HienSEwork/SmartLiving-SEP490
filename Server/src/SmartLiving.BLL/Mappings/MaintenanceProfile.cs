using AutoMapper;
using SmartLiving.BLL.DTOs.Maintenance;
using SmartLiving.DAL.Models;
using SmartLiving.DAL.Repositories.Interfaces;

namespace SmartLiving.BLL.Mappings;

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
        CreateMap<MaintenanceTaskRow, MaintenanceTaskSummaryResponse>();
        CreateMap<MaintenanceTaskRow, MaintenanceTaskLocationResponse>();
    }
}
