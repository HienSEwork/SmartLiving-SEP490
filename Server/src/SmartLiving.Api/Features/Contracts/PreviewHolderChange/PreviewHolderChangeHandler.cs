namespace SmartLiving.Api.Features.Contracts;

/// <summary>Shows who can take the contract over, from which day, and what the old holder still owes. Saves nothing.</summary>
public sealed class PreviewHolderChangeHandler(HolderChangeService holders, ContractService contracts)
{
    public async Task<HolderChangeResponse> HandleAsync(Guid id, Guid ownerId, CancellationToken cancellationToken)
    {
        var plan = await holders.PlanAsync(id, ownerId, cancellationToken);
        var owing = await contracts.OwingAsync(plan.Ends.Select(c => c.Id).ToList(), cancellationToken);
        var contract = plan.Managed.Contract;
        return new HolderChangeResponse(contract.Id, contract.ContractNo, plan.Managed.Resident.FullName, plan.HolderLeftOn,
            plan.StartDate, contract.EndDate, plan.BilledUntil, owing.Count, owing.Amount, owing.Repairs, plan.Candidates);
    }
}
