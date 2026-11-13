using System.Globalization;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Payments;

public sealed class PreviewDuesHandler(
    IMonthlyDueRepository dueRepository, IMaintenanceChargeRepository charges, PaymentAccessService access)
{
    /// <summary>
    /// The same plan as generating the dues of the period (rent of the days covered, issued utility bill, due date),
    /// one row per active contract, without saving anything. A new due also shows the repair costs it will carry.
    /// </summary>
    /// <exception cref="BusinessException">MSG02 / MSG03 for a missing or invalid period; NOT_FOUND for another owner's Mini-House.</exception>
    public async Task<IReadOnlyList<DuePreviewResponse>> HandleAsync(Actor actor, string? period, Guid? miniHouseId, CancellationToken cancellationToken)
    {
        PaymentAccessService.ScopeOf(actor);
        var current = new DateOnly(access.Today.Year, access.Today.Month, 1);
        var start = GenerateDuesHandler.ParsePeriod(period, current);
        if (miniHouseId is { } houseId && !await dueRepository.IsActiveMiniHouseOfOwnerAsync(actor.UserId, houseId, cancellationToken))
        {
            throw BusinessException.NotFound("mini-house");
        }
        var month = start.ToString("yyyy-MM", CultureInfo.InvariantCulture);
        var candidates = await dueRepository.ListCandidatesAsync(actor.UserId, miniHouseId, month, start, start.AddMonths(1).AddDays(-1),
            cancellationToken);
        var plans = DuePlanner.Plan(candidates, start, access.Today);
        var repairs = await charges.PendingTotalsAsync(
            plans.Where(p => p.Action == DueAction.Create).Select(p => p.Candidate.ContractId).ToList(), cancellationToken);
        return plans
            .Select(p =>
            {
                var other = p.Action == DueAction.Create ? repairs.GetValueOrDefault(p.Candidate.ContractId) : 0;
                return new DuePreviewResponse(p.Candidate.ContractNo, p.Candidate.RoomCode, p.Candidate.MiniHouseName,
                    p.Candidate.ResidentName, p.Action, p.Rent, p.RentDays, p.DaysInPeriod, p.Utility,
                    p.BillId is null ? null : p.Candidate.InvoiceNo, p.Total + other, p.DueDate, p.Note, other);
            })
            .ToList();
    }
}
