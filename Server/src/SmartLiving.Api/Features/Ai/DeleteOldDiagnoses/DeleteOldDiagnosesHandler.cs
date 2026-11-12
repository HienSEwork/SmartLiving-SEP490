using SmartLiving.Api.Common;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Ai;

public sealed record DeleteDiagnosesResponse(int DeletedCount);

public sealed class DeleteOldDiagnosesHandler(IAiDiagnosisRepository diagnoses, IUnitOfWork unitOfWork, TimeProvider clock)
{
    public const int MaxDays = 3650;

    public async Task<DeleteDiagnosesResponse> HandleAsync(Actor actor, int? olderThanDays, CancellationToken cancellationToken)
    {
        var days = olderThanDays ?? 0;
        if (days < 0 || days > MaxDays)
        {
            throw new BusinessException(ErrorKind.Validation, "MSG03", $"Số ngày phải từ 0 đến {MaxDays}.", "olderThanDays");
        }
        var mine = await diagnoses.ListResidentIdsAsync(actor.UserId, cancellationToken);
        if (mine.Count == 0)
        {
            return new DeleteDiagnosesResponse(0);
        }
        DateTime? before = days == 0 ? null : clock.GetUtcNow().UtcDateTime.AddDays(-days);
        var old = await diagnoses.ListDeletableAsync(mine, before, cancellationToken);
        foreach (var diagnosis in old)
        {
            diagnoses.Remove(diagnosis);
        }
        if (old.Count > 0)
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        return new DeleteDiagnosesResponse(old.Count);
    }
}
