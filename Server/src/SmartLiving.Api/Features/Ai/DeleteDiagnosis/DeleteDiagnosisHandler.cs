using SmartLiving.Api.Common;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Ai;

public sealed class DeleteDiagnosisHandler(IAiDiagnosisRepository diagnoses, IUnitOfWork unitOfWork)
{
    public async Task HandleAsync(Actor actor, Guid id, CancellationToken cancellationToken)
    {
        var diagnosis = await diagnoses.GetByIdAsync(id, cancellationToken);
        var mine = await diagnoses.ListResidentIdsAsync(actor.UserId, cancellationToken);
        if (diagnosis is null || !mine.Contains(diagnosis.ResidentId))
        {
            throw BusinessException.NotFound("AI diagnosis");
        }
        if (diagnosis.RequestId is { } requestId)
        {
            var requestNo = await diagnoses.FindRequestNoAsync(requestId, cancellationToken);
            throw new BusinessException(ErrorKind.Conflict, "DIAGNOSIS_LINKED",
                $"Chẩn đoán này đã được gửi kèm yêu cầu sửa chữa {requestNo} nên không thể xoá.");
        }
        diagnoses.Remove(diagnosis);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
