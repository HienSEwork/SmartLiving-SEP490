using AutoMapper;
using SmartLiving.BLL.DTOs.Ai;
using SmartLiving.DAL.Models;

namespace SmartLiving.BLL.Mappings;

public sealed class AiProfile : Profile
{
    public AiProfile()
    {
        CreateMap<AiDiagnosis, AiDiagnosisResponse>();
    }
}
