using AutoMapper;
using SmartLiving.Domain.Entities;

namespace SmartLiving.Api.Features.Ai;

public sealed class AiProfile : Profile
{
    public AiProfile()
    {
        CreateMap<AiDiagnosis, AiDiagnosisResponse>().ConvertUsing(d => AiDiagnosisResponse.From(d));
    }
}
